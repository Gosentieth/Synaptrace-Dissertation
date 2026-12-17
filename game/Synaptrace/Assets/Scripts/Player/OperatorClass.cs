using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.Player
{
    public enum OperatorRole { Vanguard, Strider, Engineer }

    public sealed class OperatorSpec
    {
        public OperatorRole Role;
        public string Name, Description, Ability;
        public Color Color;
        public float Health, Armor, Speed, PhaseCooldown, AbilityCooldown;
        public WeaponSpec Weapon;
    }

    public static class OperatorCatalog
    {
        public const string PreferenceKey = "Synaptrace.Operator";
        public static OperatorRole Selected => (OperatorRole)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 2);
        public static readonly OperatorSpec[] All =
        {
            new OperatorSpec { Role=OperatorRole.Vanguard, Name="VANGUARD", Description="Armored front line. Wide scatter fire and a heavy charged cannon.", Ability="BULWARK · 70% less damage for 3 seconds", Color=new Color(.98f,.66f,.29f), Health=150, Armor=.8f, Speed=9, PhaseCooldown=.7f, AbilityCooldown=12,
                Weapon=new WeaponSpec("BREACH CANNON",12,36,96,1.35f,12,13,10,6,.28f,.45f,.35f,1.05f,85,170,38,3,3,1.1f,1.8f) },
            new OperatorSpec { Role=OperatorRole.Strider, Name="STRIDER", Description="Agile recon. Accurate pulse carbine, rapid phase recovery and overdrive.", Ability="OVERDRIVE · faster firing for 4 seconds", Color=new Color(.20f,.85f,1f), Health=110, Armor=1, Speed=10.5f, PhaseCooldown=.45f, AbilityCooldown=10,
                Weapon=new WeaponSpec("PULSE CARBINE",24,72,168,1.05f,32,24,1.5f,1,.14f,.16f,.30f,.8f,65,125,42,2,2,.6f,1.1f) },
            new OperatorSpec { Role=OperatorRole.Engineer, Name="ENGINEER", Description="Field specialist. Piercing arc rifle, deep reserves and instant repair.", Ability="FIELD REPAIR · restore 50 health", Color=new Color(.43f,.95f,.64f), Health=125, Armor=.95f, Speed=9.5f, PhaseCooldown=.6f, AbilityCooldown=14,
                Weapon=new WeaponSpec("ARC RIFLE",18,54,144,1.15f,23,22,4,2,.23f,.25f,.32f,.95f,85,150,46,5,2,.7f,1.3f) }
        };
        public static OperatorSpec Get(OperatorRole role) => All[Mathf.Clamp((int)role,0,All.Length-1)];
        public static void Select(OperatorRole role) { PlayerPrefs.SetInt(PreferenceKey,Mathf.Clamp((int)role,0,2)); PlayerPrefs.Save(); }
    }

    [DisallowMultipleComponent]
    public sealed class OperatorLoadout : MonoBehaviour
    {
        public OperatorSpec Spec { get; private set; }
        public float AbilityRemaining => Mathf.Max(0,readyAt-Time.time);
        public bool AbilityActive => Time.time < activeUntil;
        public float AbilityReady01 => 1f-Mathf.Clamp01(AbilityRemaining/Spec.AbilityCooldown);
        private float readyAt, activeUntil;
        private void Awake() { Apply(OperatorCatalog.Selected); }
        private void Update()
        {
            if (GetComponent<PlayerController>().ControlsEnabled && GameFlowController.Instance?.IsGameplayActive == true && Input.GetKeyDown(KeyCode.Q)) UseAbility();
        }
        public void Apply(OperatorRole role)
        {
            if (Spec != null && Spec.Role != role)
                FindFirstObjectByType<TelemetryTracker>()?.RecordSettingChange("class=" + role);
            Spec=OperatorCatalog.Get(role);
            GetComponent<PlayerController>()?.ConfigureOperator(Spec.Speed,Spec.PhaseCooldown);
            GetComponent<PlayerVitality>()?.Configure(Spec.Health,Spec.Armor);
            GetComponent<PlayerWeaponController>()?.Equip(Spec.Weapon);
            activeUntil=0;
            readyAt=Time.time+Mathf.Min(AbilityRemaining,Spec.AbilityCooldown);
            FindFirstObjectByType<TelemetryTracker>()?.RecordEvent("class",Spec.Name);
        }
        public bool UseAbility()
        {
            if (Spec==null || AbilityRemaining>0 || GameFlowController.Instance?.IsGameplayActive != true) return false;
            var health=GetComponent<PlayerVitality>();
            if (health==null || health.IsDead) return false;
            if (Spec.Role==OperatorRole.Engineer && health.Current>=health.Maximum) return false;
            readyAt=Time.time+Spec.AbilityCooldown;
            activeUntil=Time.time+(Spec.Role==OperatorRole.Vanguard ? 3f : Spec.Role==OperatorRole.Strider ? 4f : .5f);
            if (Spec.Role==OperatorRole.Engineer) health.Heal(50);
            FindFirstObjectByType<TelemetryTracker>()?.RecordAbility(Spec.Name);
            Synaptrace.Audio.SynaptraceAudio.PlayRelay();
            return true;
        }
        public void ResetAbility() { readyAt=0; activeUntil=0; }
    }
}
