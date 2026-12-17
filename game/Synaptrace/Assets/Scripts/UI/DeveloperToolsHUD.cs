using System;
using Synaptrace.Adaptation;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Enemies;
using Synaptrace.Player;
using Synaptrace.Telemetry;
using Synaptrace.World;
using UnityEngine;

namespace Synaptrace.UI
{
    public sealed partial class PrototypeHUD
    {
        private int developerTab;
        private Vector2 eventScroll;
        private string developerMessage="";
        public void ShowDeveloperForReview(int tab=0) { developerTab=Mathf.Clamp(tab,0,3);ShowSurface(Surface.Developer,GameFlowController.EnsureExists()); }
        public void ShowClassesForReview() { ShowSurface(Surface.Classes,GameFlowController.EnsureExists()); }

        private void Shape(Rect rect,Sprite sprite,Color color)
        { Color before=GUI.color;GUI.color=color;GUI.DrawTexture(rect,sprite.texture,ScaleMode.StretchToFill,true);GUI.color=before; }
        private void DrawOperatorPortrait(Rect rect,OperatorSpec spec)
        {
            // Same original beveled plate vocabulary as the animated in-world rigs.
            float x=rect.center.x,y=rect.y,s=rect.height/300;
            Color shell=Color.Lerp(new Color(.25f,.34f,.44f),spec.Color,.4f),dark=new Color(.08f,.12f,.18f);
            Action<float,float,float,float,Color> plate=(px,py,w,h,c)=>Shape(new Rect(x+px*s,y+py*s,w*s,h*s),OperatorShapes.Hex,c);
            plate(-40,122,28,136,dark);plate(12,122,28,136,dark);
            plate(-40,182,28,74,shell);plate(12,182,28,74,shell);
            plate(-45,251,44,23,dark);plate(8,251,44,23,dark);
            plate(-45,53,90,91,dark);plate(-35,64,70,64,shell);
            plate(-50,126,100,18,dark);
            plate(-62,64,27,48,shell);plate(36,64,27,48,shell);
            plate(-58,105,22,60,dark);plate(41,105,22,60,dark);
            plate(-32,3,64,59,shell);plate(-27,8,54,12,spec.Color);
            plate(-21,30,47,13,Color.Lerp(spec.Color,Color.white,.35f));
            plate(-6,88,13,23,spec.Color);
            plate(18,136,72,19,dark);plate(77,141,31,8,shell);plate(31,134,35,5,spec.Color);
            if(spec.Role==OperatorRole.Vanguard) {plate(-69,54,41,24,spec.Color);plate(29,54,41,24,spec.Color);}
            if(spec.Role==OperatorRole.Engineer) {plate(-50,72,12,43,spec.Color);plate(42,72,12,43,spec.Color);}
            if(spec.Role==OperatorRole.Strider) plate(-33,0,12,8,spec.Color);
        }
        private void DrawVitality()
        {
            if(player==null) return;
            var hp=player.GetComponent<PlayerVitality>();var role=player.GetComponent<OperatorLoadout>();
            if(hp==null) return;
            Panel(new Rect(28,454,294,92),.94f);
            Color accent=role!=null ? role.Spec.Color : Cyan;
            Label(new Rect(45,463,170,22),role!=null ? role.Spec.Name : "VITALITY",micro,accent);
            Label(new Rect(210,463,96,22),Mathf.CeilToInt(hp.Current)+" / "+hp.Maximum.ToString("0"),small,Paper);
            ProgressBar(new Rect(45,493,259,7),hp.Health01,hp.Health01<.3f ? Sand : accent);
            Label(new Rect(45,511,259,24),role==null ? "Recovering after combat" : role.AbilityActive ? "Q   ABILITY ACTIVE" : role.AbilityRemaining>0 ? "Q   RECHARGING  "+role.AbilityRemaining.ToString("0.0")+"s" : "Q   "+(role.Spec.Role==OperatorRole.Vanguard ? "BULWARK" : role.Spec.Role==OperatorRole.Strider ? "OVERDRIVE" : "FIELD REPAIR")+" READY",micro,Muted);
            if(role!=null) ProgressBar(new Rect(45,540,259,2),role.AbilityReady01,accent);
            if(DeveloperSession.Instance?.Modified==true) Label(new Rect(410,8,460,20),"TEST SESSION · GAMEPLAY OVERRIDES RECORDED",tagStyle,Sand);
        }
        private bool CanChangeClass()
        {
            if(GameFlowController.Instance?.State==GameFlowController.FlowState.Title) return true;
            var spawn=FindFirstObjectByType<PlayerSpawnPoint>();
            return spawn!=null && player!=null && Vector2.Distance(spawn.transform.position,player.transform.position)<3;
        }
        private void DrawClasses(GameFlowController flow)
        {
            WindowHeader("OPERATOR CLASSES","Choose your equipment and ability. Switch at the title or within 3 m of your active checkpoint.",flow,"BACK",false);
            bool canChange=CanChangeClass();
            for(int i=0;i<3;i++)
            {
                var spec=OperatorCatalog.All[i];float x=100+i*364;
                bool selected=OperatorCatalog.Selected==spec.Role;
                Fill(new Rect(x,204,342,361),new Color(spec.Color.r,spec.Color.g,spec.Color.b,.065f));
                Fill(new Rect(x,204,342,3),spec.Color);
                DrawOperatorPortrait(new Rect(x+10,232,127,175),spec);
                Label(new Rect(x+143,224,192,30),spec.Name,subheading,spec.Color);
                Label(new Rect(x+143,265,182,102),spec.Description,small,Paper);
                Label(new Rect(x+143,371,182,46),spec.Health+" HP  /  "+spec.Speed+" m/s\n"+spec.Weapon.DisplayName,micro,Muted);
                Label(new Rect(x+18,434,306,52),"Q  /  "+spec.Ability+"\n"+spec.AbilityCooldown+"s cooldown",small,Paper);
                if(Click(new Rect(x+17,508,308,39),selected ? "EQUIPPED" : canChange ? "EQUIP "+spec.Name : "RETURN TO CHECKPOINT",selected,canChange && !selected))
                {
                    OperatorCatalog.Select(spec.Role);
                    var role=player!=null ? player.GetComponent<OperatorLoadout>() : FindFirstObjectByType<OperatorLoadout>();
                    role?.Apply(spec.Role);role?.GetComponent<PlayerWeaponController>()?.RefillAtCheckpoint();
                    difficulty?.NotifyClassChanged();
                }
            }
            Label(new Rect(100,589,1060,35),"All classes share the same jump and wall-jump geometry. Health recovers after six seconds without damage.",small,Muted);
        }
        private void Metric(float x,float y,string name,string value,Color? accent=null)
        {
            Label(new Rect(x,y,236,23),name,micro,Muted);
            Label(new Rect(x+242,y,260,27),value,small,accent??Paper);
            Line(new Vector2(x,y+30),new Vector2(x+496,y+30),new Color(.18f,.25f,.29f));
        }
        private void DrawDeveloper(GameFlowController flow)
        {
            WindowHeader("SETTINGS / DEVELOPER TOOLS","Local diagnostics and controlled gameplay tests. Exported overrides are labelled and suspend learning for this session.",flow,"BACK",false);
            if(surface==Surface.None) surface=Surface.Settings;
            var dev=DeveloperSession.Instance;var tracker=FindFirstObjectByType<TelemetryTracker>();
            if(dev==null || player==null) { Label(new Rect(100,240,1050,90),"Developer controls are available in the open-world campaign.",body,Paper);return; }
            string[] tabs={"OVERVIEW","COMBAT & SANDBOX","AI & EXPERIMENT","EVENT HISTORY"};
            for(int i=0;i<4;i++) if(Click(new Rect(100+i*273,204,259,37),tabs[i],developerTab==i)) developerTab=i;
            var hp=player.GetComponent<PlayerVitality>();var role=player.GetComponent<OperatorLoadout>();
            var stats=tracker!=null ? tracker.CreateSnapshot() : new LevelTelemetrySnapshot();
            if(developerTab==0)
            {
                Metric(100,265,"FPS / FRAME AVERAGE",dev.Fps.ToString("0")+" / "+dev.AverageMs.ToString("0.00")+" ms",Cyan);
                Metric(100,307,"P95 / PEAK FRAME",dev.P95Ms.ToString("0.00")+" / "+dev.PeakMs.ToString("0.00")+" ms");
                Metric(100,349,"MANAGED MEMORY / SAMPLES",(GC.GetTotalMemory(false)/1048576f).ToString("0.0")+" MB / "+dev.SampleCount);
                Metric(100,391,"DISPLAY / FIXED STEP",Screen.width+"×"+Screen.height+" / "+(Time.fixedDeltaTime*1000).ToString("0")+" ms");
                Metric(100,433,"POSITION X, Y",player.transform.position.x.ToString("0.00")+", "+player.transform.position.y.ToString("0.00"));
                Metric(100,475,"VELOCITY X, Y",player.CurrentVelocity.x.ToString("0.00")+", "+player.CurrentVelocity.y.ToString("0.00"));
                Metric(100,517,"GROUNDED / WALL / PHASE",player.IsGrounded+" / "+player.IsWallSliding+" / "+player.IsPhasing);
                Metric(655,265,"CLASS / HEALTH",role.Spec.Name+" / "+hp.Current.ToString("0")+" of "+hp.Maximum);
                Metric(655,307,"SHOTS / SUCCESSFUL SHOTS",stats.shotCount+" / "+stats.successfulShotCount);
                Metric(655,349,"SHOT ACCURACY / IMPACTS",(stats.shotCount>0 ? (100f*stats.successfulShotCount/stats.shotCount).ToString("0.0") : "0")+"% / "+stats.hitCount);
                Metric(655,391,"DAMAGE DEALT / TAKEN",stats.damageDealt.ToString("0.0")+" / "+stats.damageTaken.ToString("0.0"));
                Metric(655,433,"DEATHS / RETRIES / KILLS",stats.deathCount+" / "+stats.retryCount+" / "+stats.enemyDefeatCount);
                Metric(655,475,"ACTIVE PLAY / ENCOUNTERS",FormatTime(stats.elapsedTime)+" / "+(tracker?.EncounterAttempts.Count??0));
                Metric(655,517,"ENEMIES / ABILITIES / RELOADS",FindObjectsByType<RushEnemyController>(FindObjectsSortMode.None).Length+" / "+stats.abilityCount+" / "+stats.reloadCount);
            }
            else if(developerTab==1)
            {
                if(Click(new Rect(100,268,494,39),"INVULNERABILITY   "+(dev.GodMode ? "ON" : "OFF"),dev.GodMode)) dev.SetOverride("god",!dev.GodMode);
                if(Click(new Rect(100,317,494,39),"INFINITE AMMO   "+(dev.InfiniteAmmo ? "ON" : "OFF"),dev.InfiniteAmmo)) {dev.SetOverride("ammo",!dev.InfiniteAmmo);if(dev.InfiniteAmmo) weapon.RefillAtCheckpoint();}
                if(Click(new Rect(100,366,494,39),"FREEZE ENEMIES & BOSS   "+(dev.FreezeEnemies ? "ON" : "OFF"),dev.FreezeEnemies)) dev.SetOverride("enemies",!dev.FreezeEnemies);
                Label(new Rect(100,420,490,24),"PLAYBACK SPEED",micro,Muted);
                float[] speeds={.25f,.5f,1};for(int i=0;i<3;i++) if(Click(new Rect(100+i*168,449,157,38),speeds[i]+"×",Mathf.Approximately(dev.Speed,speeds[i]))) dev.SetSpeed(speeds[i]);
                if(Click(new Rect(100,511,494,39),"RESET TEST OVERRIDES")) dev.ResetOverrides();
                if(Click(new Rect(655,268,495,39),"RESTORE HEALTH & AMMO")) {dev.MarkModified("resources restored");hp.Restore();weapon.RefillAtCheckpoint();role.ResetAbility();}
                if(Click(new Rect(655,317,495,39),"SPAWN PRACTICE TARGET")) dev.CreateTarget();
                if(Click(new Rect(655,366,495,39),"RESUME + APPLY A 20-DAMAGE HIT")) {dev.QueueDamage();surface=Surface.None;flow.ResumeGame();}
                if(Click(new Rect(655,415,495,39),"RETURN TO CHECKPOINT")) {dev.MarkModified("checkpoint return");flow.RestartCurrentLevel();surface=Surface.None;}
                if(Click(new Rect(655,464,495,39),"LIVE OVERLAY   "+(dev.Overlay ? "ON" : "OFF")+"  /  F3",dev.Overlay)) {dev.Overlay=!dev.Overlay;showTelemetryPanel=dev.Overlay;}
                Label(new Rect(655,518,495,51),"Test flags last for this session. Start/continue from the title to begin a fresh session without overrides.",small,Muted);
            }
            else if(developerTab==2)
            {
                Metric(100,265,"CONDITION / TIER",difficulty?.CurrentPolicySummary??"Unavailable",Cyan);
                Metric(100,307,"DECISIONS / UPDATES",(difficulty?.DecisionCount??0)+" / "+(difficulty?.OnlineUpdateCount??0));
                Metric(100,349,"REWARD / WINDOW LEFT",(difficulty?.LastReward??0).ToString("0.000")+" / "+(difficulty?.ObservationSecondsRemaining??0).ToString("0.0")+"s");
                Label(new Rect(100,400,495,83),difficulty?.LastObservationSummary??"Waiting for observations",body,Paper);
                Label(new Rect(100,494,495,61),difficulty?.ModelSource??"",small,Muted);
                if(Click(new Rect(655,266,495,38),"ONLINE LEARNING   "+(difficulty?.TestingSuspended==true ? "SUSPENDED" : difficulty?.OnlineLearningEnabled==true ? "ON" : "OFF"),false,difficulty!=null && !difficulty.TestingSuspended)) difficulty.SetOnlineLearning(!difficulty.OnlineLearningEnabled);
                if(Click(new Rect(655,315,495,38),resetLearningArmed ? "CONFIRM POLICY RESET" : "RESET TO BUNDLED POLICY")) {if(resetLearningArmed) {difficulty?.ResetLearning();resetLearningArmed=false;}else resetLearningArmed=true;}
                Label(new Rect(655,371,495,34),difficulty?.TestingSuspended==true ? "LEARNING SUSPENDED: TEST OVERRIDES" : "LEARNER OBSERVES ACTIVE GAMEPLAY ONLY",micro,difficulty?.TestingSuspended==true ? Sand : Cyan);
                Label(new Rect(655,414,495,26),"TEST LABEL (stored locally with export)",micro,Muted);
                dev.TestLabel=GUI.TextField(new Rect(655,449,495,35),dev.TestLabel,80);
                Label(new Rect(655,506,495,63),"Choose Static, Rule based or Q-learning in Settings. Keep class and condition fixed when comparing runs.",small,Muted);
            }
            else
            {
                var rows=tracker?.Events;
                eventScroll=GUI.BeginScrollView(new Rect(100,263,1050,299),eventScroll,new Rect(0,0,1028,Mathf.Max(297,(rows?.Count??0)*34)));
                if(rows!=null) for(int i=0;i<rows.Count;i++)
                { Label(new Rect(0,i*34,88,27),rows[i].time.ToString("0.0")+"s",micro,Muted);Label(new Rect(91,i*34,146,27),rows[i].kind,micro,Cyan);Label(new Rect(240,i*34,782,30),rows[i].detail,small,Paper); }
                GUI.EndScrollView();
            }
            if(Click(new Rect(100,597,278,36),"EXPORT TEST BUNDLE",true))
            { string path=dev.Export();developerMessage=string.IsNullOrEmpty(path) ? "Export failed: "+dev.ExportError : "Saved JSON, CSV and AI decisions. OPEN EXPORT FOLDER to inspect."; }
            if(Click(new Rect(394,597,247,36),"OPEN EXPORT FOLDER",false,!string.IsNullOrEmpty(dev.LastExport))) Application.OpenURL(new Uri(dev.LastExport+System.IO.Path.DirectorySeparatorChar).AbsoluteUri);
            Label(new Rect(660,585,500,52),string.IsNullOrEmpty(developerMessage) ? "Bundle: session + events JSON, gameplay/performance CSV, policy decisions and configuration manifest." : developerMessage,small,Muted);
        }
    }
}
