using Synaptrace.Core;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerVitality : MonoBehaviour
    {
        public float Maximum { get; private set; }=125;
        public float Current { get; private set; }=125;
        public float Health01 => Current/Maximum;
        public bool IsDead => Current<=0;
        public bool IsInvulnerable => Time.time<protectedUntil;
        public float LastHitAt { get; private set; }=-100;
        public string LastDamageSource { get; private set; }="None";
        private float armor=1, protectedUntil;
        private PlayerController player;
        private void Awake() { player=GetComponent<PlayerController>(); }
        public void Configure(float maximum,float multiplier)
        {
            float fraction=Health01;
            Maximum=Mathf.Max(1,maximum); armor=Mathf.Clamp(multiplier,.1f,1f);
            Current=Maximum*fraction;
        }
        public bool TakeDamage(float amount,string source,bool hazard=false,Vector2 direction=default)
        {
            if (amount<=0 || IsDead || IsInvulnerable || GameFlowController.Instance?.IsGameplayActive != true) return false;
            if (DeveloperSession.Instance?.GodMode==true || (!hazard && player!=null && player.IsPhasing)) return false;
            var loadout=GetComponent<OperatorLoadout>();
            float shield=loadout!=null && loadout.Spec.Role==OperatorRole.Vanguard && loadout.AbilityActive ? .3f : 1;
            float dealt=Mathf.Min(Current,amount*armor*shield);
            Current-=dealt; LastHitAt=Time.time; LastDamageSource=source; protectedUntil=Time.time+.85f;
            var tracker=FindFirstObjectByType<TelemetryTracker>();
            tracker?.RecordDamage(dealt,source,hazard);
            if (Current<=0) LevelManager.Instance?.RegisterPlayerDeath(source,false);
            else if (direction.sqrMagnitude>.01f) player?.ApplyDamageImpulse(direction.normalized);
            return true;
        }
        public void Heal(float amount) { Current=Mathf.Min(Maximum,Current+Mathf.Max(0,amount)); }
        public void Restore() { Current=Maximum; protectedUntil=Time.time+1.25f; LastHitAt=-100; }
        private void Update()
        {
            if (!IsDead && GameFlowController.Instance?.IsGameplayActive==true && Time.time-LastHitAt>6) Heal(Time.deltaTime*8);
        }
    }
}
