using System;
using System.Collections.Generic;
using System.IO;
using Synaptrace.Adaptation;
using Synaptrace.Combat;
using Synaptrace.Player;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.Core
{
    /// <summary>Explicit, local testing controls. Overrides never persist into a fresh launch.</summary>
    public sealed class DeveloperSession : MonoBehaviour
    {
        public static DeveloperSession Instance { get; private set; }
        public bool GodMode { get; private set; }
        public bool InfiniteAmmo { get; private set; }
        public bool FreezeEnemies { get; private set; }
        public bool Modified { get; private set; }
        public bool Overlay { get; set; }
        public float Speed { get; private set; }=1;
        public float AverageMs { get; private set; }
        public float P95Ms { get; private set; }
        public float PeakMs { get; private set; }
        public float Fps => AverageMs>0 ? 1000/AverageMs : 0;
        public string LastExport { get; private set; }="";
        public string ExportError { get; private set; }="";
        public string TestLabel { get; set; }="local-test";
        public int SampleCount => samples.Count;
        private readonly List<FrameSample> samples=new List<FrameSample>();
        private readonly Queue<float> frameTimes=new Queue<float>();
        private float nextSample;
        private float pendingDamage;
        private float startedAt;
        private void Awake() { Instance=this; startedAt=Time.unscaledTime; }
        public void SetOverride(string key,bool enabled)
        {
            if (key=="god") GodMode=enabled;
            if (key=="ammo") InfiniteAmmo=enabled;
            if (key=="enemies") FreezeEnemies=enabled;
            MarkModified(key+"="+enabled);
        }
        public void SetSpeed(float speed) { Speed=Mathf.Clamp(speed,.25f,1f); MarkModified("speed="+Speed); }
        public void MarkModified(string reason)
        {
            Modified=true;
            FindFirstObjectByType<TelemetryTracker>()?.RecordEvent("developer",reason);
            FindFirstObjectByType<DifficultyManager>()?.SuspendForTesting();
        }
        public void ResetOverrides()
        { GodMode=false; InfiniteAmmo=false; FreezeEnemies=false; Speed=1; pendingDamage=0; MarkModified("overrides reset; session remains labelled test"); }
        public void QueueDamage() { pendingDamage=20; MarkModified("queued test hit"); }
        public void CreateTarget()
        {
            var player=GetComponent<PlayerController>();
            var existing=GameObject.Find("Developer practice target");
            if (existing!=null) Destroy(existing);
            var target=new GameObject("Developer practice target");
            target.transform.position=player.transform.position+Vector3.right*player.FacingDirection*3;
            var collider=target.AddComponent<BoxCollider2D>(); collider.isTrigger=true; collider.size=Vector2.one;
            var sr=target.AddComponent<SpriteRenderer>(); sr.sprite=OperatorShapes.Hex; sr.color=new Color(.96f,.5f,.23f); sr.sortingOrder=20;
            target.transform.localScale=new Vector3(.8f,1.3f,1);
            target.AddComponent<EnemyHealth>().Configure(500);
            MarkModified("practice target spawned");
        }
        private void Update()
        {
            float ms=Time.unscaledDeltaTime*1000;
            frameTimes.Enqueue(ms); if(frameTimes.Count>240) frameTimes.Dequeue();
            PeakMs=Mathf.Max(PeakMs,ms);
            bool playing=GameFlowController.Instance?.IsGameplayActive==true;
            if (playing)
            {
                Time.timeScale=Speed;
                var vitality=GetComponent<PlayerVitality>();
                if(pendingDamage>0 && !GodMode && vitality!=null && !vitality.IsInvulnerable)
                { vitality.TakeDamage(pendingDamage,"developer test"); pendingDamage=0; }
            }
            if(Time.unscaledTime<nextSample) return;
            nextSample=Time.unscaledTime+.25f;
            var values=frameTimes.ToArray(); Array.Sort(values);
            float total=0; foreach(float value in values) total+=value;
            AverageMs=total/Mathf.Max(1,values.Length); P95Ms=values.Length>0 ? values[Mathf.Min(values.Length-1,Mathf.FloorToInt(values.Length*.95f))] : 0;
            if (!playing) return;
            if(samples.Count>=14400) samples.RemoveAt(0);
            var health=GetComponent<PlayerVitality>(); var weapon=GetComponent<PlayerWeaponController>();
            samples.Add(new FrameSample { time=Time.unscaledTime-startedAt, x=transform.position.x,y=transform.position.y,hp=health.Current,ammo=weapon.MagazineAmmo,frameMs=ms,averageMs=AverageMs,p95Ms=P95Ms });
        }
        public string Export()
        {
            ExportError="";
            try
            {
                var tracker=FindFirstObjectByType<TelemetryTracker>(); var difficulty=FindFirstObjectByType<DifficultyManager>();
                string folder=Path.Combine(GameDataPath.Root,"developer",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"telemetry.json"),tracker!=null ? tracker.ToExperimentJson() : "{}");
                File.WriteAllText(Path.Combine(folder,"manifest.json"),JsonUtility.ToJson(new Manifest { utc=DateTime.UtcNow.ToString("O"),version=Application.version,label=TestLabel,modified=Modified,godMode=GodMode,infiniteAmmo=InfiniteAmmo,frozenEnemies=FreezeEnemies,speed=Speed,operatorClass=GetComponent<OperatorLoadout>().Spec.Name,mode=difficulty?.ModeLabel,onlineLearning=difficulty!=null && difficulty.OnlineLearningEnabled && !Modified },true));
                var csv=new System.Text.StringBuilder("elapsed_realtime_s,x,y,hp,ammo,frame_ms,mean_frame_ms,p95_frame_ms\n");
                foreach(var s in samples) csv.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0:F3},{1:F3},{2:F3},{3:F2},{4},{5:F3},{6:F3},{7:F3}\n",s.time,s.x,s.y,s.hp,s.ammo,s.frameMs,s.averageMs,s.p95Ms);
                File.WriteAllText(Path.Combine(folder,"samples.csv"),csv.ToString());
                string policy=difficulty?.ExportSession();
                if(!string.IsNullOrEmpty(policy) && File.Exists(policy)) File.Copy(policy,Path.Combine(folder,"decisions.jsonl"));
                LastExport=folder;
                tracker?.RecordEvent("export",folder);
                return folder;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { ExportError=e.Message; return ""; }
        }
        private void OnDestroy() { if(Instance==this) Instance=null; }
        [Serializable] private sealed class Manifest { public string utc,version,label,operatorClass,mode; public bool modified,godMode,infiniteAmmo,frozenEnemies,onlineLearning; public float speed; }
        private struct FrameSample { public float time,x,y,hp,frameMs,averageMs,p95Ms; public int ammo; }
    }
}
