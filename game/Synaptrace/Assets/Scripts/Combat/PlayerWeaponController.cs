using System.Collections;
using System.Collections.Generic;
using Synaptrace.Core;
using Synaptrace.Player;
using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.Combat
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerWeaponController : MonoBehaviour
    {
        private sealed class WeaponInstance
        {
            public WeaponInstance(int magazine, int reserve)
            {
                Magazine = magazine;
                Reserve = reserve;
            }

            public int Magazine;
            public int Reserve;
        }

        private const float CoreWeaponVisualScale = 0.64f;
        private const float CoreWeaponMuzzleDistance = 0.58f;
        private const float BoltCooldownSeconds = 0.5f;

        private PlayerController player;
        private WeaponInstance weapon;
        private SpriteRenderer heldWeaponRenderer;
        private Transform weaponMount;
        private float nextFireTime;
        private float reloadCompleteTime;
        private float recoilTimeRemaining;
        private float recoilDuration;
        private float visualRecoilDistance;
        private float chargeStartedAt;
        private bool reloading;
        private bool charging;
        private Vector2 lastAimDirection = Vector2.right;
        private WeaponSpec equippedSpec;
        private OperatorLoadout loadout;
        private Transform gunBody,barrel,magazine,signal;
        private float visualAngle;
        private float reloadStartedAt;
        public WeaponSpec Spec => equippedSpec ?? WeaponCatalog.Core;
        public Vector2 AimDirection => lastAimDirection;
        public float Reload01 => reloading ? Mathf.Clamp01((Time.time-reloadStartedAt)/Spec.ReloadSeconds) : 0;
        public Vector3 TriggerHand => heldWeaponRenderer!=null ? heldWeaponRenderer.transform.position : transform.position;
        public Vector3 SupportHand => magazine!=null && reloading ? magazine.position : heldWeaponRenderer!=null ? heldWeaponRenderer.transform.TransformPoint(new Vector3(.25f,-.04f,0)) : transform.position;
        public void Equip(WeaponSpec spec)
        {
            equippedSpec=spec; CancelCharge();CancelReload();
            if(weapon!=null) { weapon.Magazine=Mathf.Min(weapon.Magazine,spec.MagazineSize);weapon.Reserve=Mathf.Min(weapon.Reserve,spec.MaxReserve); }
        }

        public int ActiveSlot => 0;
        public bool IsArmed => weapon != null;
        public bool IsReloading => reloading;
        public bool IsCharging => charging;
        public int OccupiedSlotCount => weapon != null ? 1 : 0;
        public string ActiveWeaponName => weapon != null ? Spec.DisplayName : "UNARMED";
        public int MagazineAmmo => weapon != null ? weapon.Magazine : 0;
        public int ReserveAmmo => weapon != null ? weapon.Reserve : 0;
        public string ReloadStatus => reloading ? "RELOADING" : string.Empty;
        public float Charge01 => charging
            ? Mathf.Clamp01((Time.time - chargeStartedAt) / Spec.FullChargeSeconds)
            : 0f;
        public bool LastShotWasCharged { get; private set; }
        public float LastAppliedRecoil { get; private set; }
        public Transform WeaponMount => weaponMount;
        public bool HeldWeaponIsAnchored => heldWeaponRenderer != null
            && weaponMount != null
            && heldWeaponRenderer.transform.parent == weaponMount;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            loadout=GetComponent<OperatorLoadout>();
            if(loadout!=null) equippedSpec=loadout.Spec.Weapon;
            CreateHeldWeaponVisual();
            UpdateHeldWeaponVisual();
        }

        private void Update()
        {
            recoilTimeRemaining = Mathf.Max(0f, recoilTimeRemaining - Time.deltaTime);

            if (reloading && Time.time >= reloadCompleteTime)
            {
                CompleteReload();
            }

            UpdateAim();
            UpdateHeldWeaponVisual();

            if (!CanAcceptCombatInput())
            {
                CancelCharge();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                BeginReload();
            }

            if (weapon == null)
            {
                CancelCharge();
                return;
            }

            if(loadout!=null)
            {
                if(Input.GetMouseButton(0) && !charging) TryFire(lastAimDirection);
                if(Input.GetMouseButtonDown(1)) BeginCharge();
                if(charging && Input.GetMouseButtonUp(1)) ReleaseCharge(lastAimDirection);
                return;
            }
            if (TriggerPressedThisFrame())
            {
                BeginCharge();
            }

            if (charging && TriggerReleasedThisFrame())
            {
                ReleaseCharge(lastAimDirection);
            }
        }

        public string GetSlotName(int slotIndex)
        {
            return slotIndex == 0 && weapon != null ? Spec.DisplayName : "EMPTY";
        }

        public void RefillAtCheckpoint()
        {
            if (weapon == null) TryPickup(out _);
            if (weapon == null) return;
            weapon.Magazine = Spec.MagazineSize;
            weapon.Reserve = Spec.MaxReserve;
            CancelCharge();
            CancelReload();
            nextFireTime = 0f;
        }

        public bool TryPickup(out string message)
        {
            WeaponSpec spec = Spec;

            if (weapon != null)
            {
                int previousReserve = weapon.Reserve;
                weapon.Reserve = Mathf.Min(spec.MaxReserve, weapon.Reserve + spec.PickupReserve);
                message = weapon.Reserve > previousReserve
                    ? spec.DisplayName + " CORE CHARGE +" + (weapon.Reserve - previousReserve)
                    : spec.DisplayName + " CHARGE FULL";
                return weapon.Reserve > previousReserve;
            }

            weapon = new WeaponInstance(spec.MagazineSize, spec.PickupReserve);
            CancelReload();
            UpdateHeldWeaponVisual();
            message = spec.DisplayName + (loadout!=null ? " ACQUIRED  //  LMB: FIRE  RMB: CHARGE" : " ACQUIRED  //  TAP: SCATTER  HOLD: BOLT");
            return true;
        }

        public bool BeginCharge()
        {
            if (weapon == null || charging || reloading || Time.time < nextFireTime)
            {
                return false;
            }

            if (weapon.Magazine <= 0)
            {
                BeginReload();
                return false;
            }

            charging = true;
            chargeStartedAt = Time.time;
            return true;
        }

        public static bool IsChargedRelease(float heldSeconds)
        {
            return heldSeconds >= WeaponCatalog.Core.ChargeThresholdSeconds;
        }

        public bool ReleaseCharge(Vector2 direction)
        {
            if (!charging)
            {
                return false;
            }

            float heldSeconds = Time.time - chargeStartedAt;
            charging = false;

            if (heldSeconds>=Spec.ChargeThresholdSeconds)
            {
                float boltCharge = Mathf.InverseLerp(
                    Spec.ChargeThresholdSeconds,
                    Spec.FullChargeSeconds,
                    heldSeconds);
                return TryFireChargedBolt(direction, boltCharge);
            }

            return TryFire(direction);
        }

        public bool TryFire(Vector2 direction)
        {
            WeaponSpec spec = Spec;

            if (!TryConsumeShot(1, spec.QuickFireInterval))
            {
                return false;
            }

            Vector2 normalizedDirection = NormalizeDirection(direction);
            LastShotWasCharged = false;

            for (int pellet = 0; pellet < spec.QuickPellets; pellet++)
            {
                float spread = Random.Range(-spec.QuickSpreadDegrees, spec.QuickSpreadDegrees);
                Vector2 shotDirection = Quaternion.Euler(0f, 0f, spread) * normalizedDirection;
                ResolveHitscan(
                    spec.QuickDamage,
                    spec.QuickRange,
                    1,
                    shotDirection,
                    WeaponCatalog.SignalColor,
                    0.038f,
                    0.055f);
            }

            ApplyRecoil(normalizedDirection, spec.QuickRecoilImpulse, 0.075f, 0.1f, 0.09f);
            CreateMuzzleFlash(normalizedDirection, WeaponCatalog.SignalColor, 3, 0.32f);
            PixelCombatFx.EmitShell(GetEjectionPosition(normalizedDirection), normalizedDirection, 2);
            QueueReloadIfEmpty();
            return true;
        }

        public bool TryFireChargedBolt(Vector2 direction, float charge01 = 1f)
        {
            WeaponSpec spec = Spec;
            float resolvedCharge = Mathf.Clamp01(charge01);

            if (!TryConsumeShot(spec.BoltAmmoCost, BoltCooldownSeconds))
            {
                return false;
            }

            Vector2 normalizedDirection = NormalizeDirection(direction);
            float recoilImpulse = spec.ResolveBoltRecoil(resolvedCharge);
            LastShotWasCharged = true;

            ResolveHitscan(
                spec.ResolveBoltDamage(resolvedCharge),
                spec.BoltRange,
                spec.BoltPenetration,
                normalizedDirection,
                WeaponCatalog.BoltColor,
                Mathf.Lerp(0.12f, 0.18f, resolvedCharge),
                0.14f);

            ApplyRecoil(normalizedDirection, recoilImpulse, 0.18f, 0.17f, 0.2f);
            CreateMuzzleFlash(normalizedDirection, WeaponCatalog.BoltColor, 6, 0.48f);
            PixelCombatFx.EmitShell(GetEjectionPosition(normalizedDirection), normalizedDirection, 4);
            QueueReloadIfEmpty();
            return true;
        }

        public bool BeginReload()
        {
            if (weapon == null || reloading || weapon.Reserve <= 0)
            {
                return false;
            }

            WeaponSpec spec = Spec;

            if (weapon.Magazine >= spec.MagazineSize)
            {
                return false;
            }

            CancelCharge();
            reloading = true;
            reloadStartedAt=Time.time;
            FindFirstObjectByType<Synaptrace.Telemetry.TelemetryTracker>()?.RecordReload();
            reloadCompleteTime = Time.time + spec.ReloadSeconds;
            return true;
        }

        public void CompleteReloadImmediatelyForTests()
        {
            CompleteReload();
        }

        private bool TryConsumeShot(int ammoCost, float cooldownSeconds)
        {
            if (weapon == null || reloading || Time.time < nextFireTime)
            {
                return false;
            }

            if (weapon.Magazine < ammoCost)
            {
                BeginReload();
                return false;
            }

            if(DeveloperSession.Instance?.InfiniteAmmo != true) weapon.Magazine -= ammoCost;
            FindFirstObjectByType<Synaptrace.Telemetry.TelemetryTracker>()?.RecordShot();
            float rate=loadout!=null && loadout.Spec.Role==OperatorRole.Strider && loadout.AbilityActive ? .6f : 1;
            nextFireTime = Time.time + cooldownSeconds*rate;
            return true;
        }

        private void ApplyRecoil(
            Vector2 direction,
            float impulse,
            float weaponKickDistance,
            float weaponKickDuration,
            float movementLockSeconds)
        {
            LastAppliedRecoil = impulse;
            visualRecoilDistance = weaponKickDistance;
            recoilDuration = weaponKickDuration;
            recoilTimeRemaining = weaponKickDuration;
            player?.ApplyWeaponRecoil(direction, impulse,loadout!=null ? 0f : movementLockSeconds);
        }

        private bool CanAcceptCombatInput()
        {
            if (player == null || !player.ControlsEnabled)
            {
                return false;
            }

            GameFlowController flow = GameFlowController.Instance;
            return flow == null || flow.State == GameFlowController.FlowState.Playing;
        }

        private void UpdateAim()
        {
            if(!CanAcceptCombatInput()) return;
            Camera camera = Camera.main;

            if (camera == null)
            {
                lastAimDirection = new Vector2(player != null ? player.FacingDirection : 1f, 0f);
                player?.FaceAimDirection(lastAimDirection.x);
                return;
            }

            Vector3 mouseWorld = camera.ScreenToWorldPoint(Input.mousePosition);
            Vector2 requested = mouseWorld - transform.position;

            if (requested.sqrMagnitude > 0.02f)
            {
                float target=Mathf.Atan2(requested.y,requested.x)*Mathf.Rad2Deg;
                float current=Mathf.Atan2(lastAimDirection.y,lastAimDirection.x)*Mathf.Rad2Deg;
                float smoothed=Mathf.LerpAngle(current,target,1-Mathf.Exp(-32*Time.deltaTime));
                lastAimDirection = new Vector2(Mathf.Cos(smoothed*Mathf.Deg2Rad),Mathf.Sin(smoothed*Mathf.Deg2Rad));
                player?.FaceAimDirection(lastAimDirection.x);
            }
        }

        private void CreateHeldWeaponVisual()
        {
            GameObject visual = new GameObject("Held Core Weapon");
            visual.transform.SetParent(transform, false);
            heldWeaponRenderer = visual.AddComponent<SpriteRenderer>();
            heldWeaponRenderer.sortingOrder = PlayerVisualFactory.PlayerSortingOrder - 1;
            TryBindWeaponMount();
            if(loadout!=null)
            {
                gunBody=GunPart("Receiver",new Vector2(.15f,0),new Vector2(.49f,.17f),new Color(.18f,.24f,.32f),24);
                barrel=GunPart("Barrel",new Vector2(.47f,.02f),new Vector2(.27f,.07f),new Color(.56f,.66f,.72f),24);
                magazine=GunPart("Magazine",new Vector2(.12f,-.115f),new Vector2(.10f,.18f),new Color(.10f,.14f,.20f),23);
                signal=GunPart("Energy rail",new Vector2(.18f,.067f),new Vector2(.27f,.024f),loadout.Spec.Color,25);
                GunPart("Stock",new Vector2(-.17f,-.02f),new Vector2(.16f,.13f),new Color(.10f,.15f,.20f),23);
            }
        }

        private Transform GunPart(string name,Vector2 position,Vector2 size,Color color,int order)
        {
            var part=new GameObject(name);part.transform.SetParent(heldWeaponRenderer.transform,false);part.transform.localPosition=position;part.transform.localScale=new Vector3(size.x,size.y,1);
            var sr=part.AddComponent<SpriteRenderer>();sr.sprite=OperatorShapes.Hex;sr.color=color;sr.sortingOrder=order;return part.transform;
        }
        public void UpdateVisualPose() => UpdateHeldWeaponVisual();

        private void UpdateHeldWeaponVisual()
        {
            if (heldWeaponRenderer == null)
            {
                return;
            }

            TryBindWeaponMount();
            heldWeaponRenderer.enabled = weapon != null;
            if(gunBody!=null) foreach(Transform part in heldWeaponRenderer.transform) part.gameObject.SetActive(weapon!=null);

            if (weapon == null)
            {
                return;
            }

            if(loadout==null) heldWeaponRenderer.sprite = PixelArtLibrary.GetCoreWeapon();
            heldWeaponRenderer.color = Color.Lerp(Color.white, WeaponCatalog.BoltColor, Charge01 * 0.42f);
            Vector2 direction = NormalizeDirection(lastAimDirection);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float recoil = recoilDuration > 0f
                ? Mathf.Clamp01(recoilTimeRemaining / recoilDuration) * visualRecoilDistance
                : 0f;
            Vector3 mountPosition = weaponMount != null
                ? weaponMount.position
                : transform.position + new Vector3(0f, 0.06f, 0f);
            heldWeaponRenderer.transform.position = mountPosition - (Vector3)(direction * recoil);
            heldWeaponRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            heldWeaponRenderer.transform.localScale = new Vector3(
                CoreWeaponVisualScale,
                direction.x < 0f ? -CoreWeaponVisualScale : CoreWeaponVisualScale,
                1f);
            if(loadout!=null)
            {
                heldWeaponRenderer.enabled=false;
                float reloadTilt=reloading ? Mathf.Sin(Reload01*Mathf.PI)*-35 : 0;
                float kick=recoilDuration>0 ? Mathf.Clamp01(recoilTimeRemaining/recoilDuration) : 0;
                visualAngle=angle+((direction.x<0) ? -1 : 1)*(reloadTilt+kick*6);
                heldWeaponRenderer.transform.rotation=Quaternion.Euler(0,0,visualAngle);
                heldWeaponRenderer.transform.localScale=new Vector3(1,direction.x<0 ? -1 : 1,1);
                magazine.localPosition=new Vector3(.12f,-.115f-(reloading ? Mathf.Sin(Reload01*Mathf.PI)*.18f : 0),0);
                float width=loadout.Spec.Role==OperatorRole.Vanguard ? .23f : loadout.Spec.Role==OperatorRole.Engineer ? .15f : .12f;
                gunBody.localScale=new Vector3(.49f,width,1);
                signal.GetComponent<SpriteRenderer>().color=Color.Lerp(loadout.Spec.Color,Color.white,Charge01);
            }
        }

        private void ResolveHitscan(
            float damage,
            float range,
            int penetration,
            Vector2 direction,
            Color color,
            float tracerWidth,
            float tracerLifetime)
        {
            Vector2 origin = GetMuzzlePosition(direction);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, range, Physics2D.AllLayers);
            HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
            int penetrationsRemaining = Mathf.Max(1, penetration);
            Vector2 tracerEnd = origin + direction * range;
            bool impacted = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit2D hit = hits[i];

                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                EnemyHealth health = hit.collider.GetComponentInParent<EnemyHealth>();

                if (health != null && damaged.Add(health))
                {
                    FindFirstObjectByType<Synaptrace.Telemetry.TelemetryTracker>()?.RecordHit();
                    float before=health.CurrentHealth;
                    health.TakeDamage(damage, hit.point, direction);
                    FindFirstObjectByType<Synaptrace.Telemetry.TelemetryTracker>()?.RecordDamageDealt(Mathf.Max(0,before-health.CurrentHealth));
                    tracerEnd = hit.point;
                    impacted = true;
                    penetrationsRemaining--;

                    if (penetrationsRemaining <= 0)
                    {
                        break;
                    }

                    continue;
                }

                if (!hit.collider.isTrigger)
                {
                    tracerEnd = hit.point;
                    impacted = true;
                    break;
                }
            }

            CreateTracer(origin, tracerEnd, color, tracerWidth, tracerLifetime);

            if (impacted)
            {
                PixelCombatFx.EmitImpact(tracerEnd, color, -direction);
            }
        }

        private void CreateTracer(
            Vector2 start,
            Vector2 end,
            Color color,
            float width,
            float lifetime)
        {
            GameObject tracer = new GameObject(width >= 0.1f ? "Charged Core Bolt" : "Core Scatter Tracer");
            LineRenderer line = tracer.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = width;
            line.endWidth = width * 0.28f;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.sortingOrder = 30;
            Destroy(tracer, lifetime);
        }

        private void CreateMuzzleFlash(Vector2 direction, Color color, int particleCount, float scale)
        {
            GameObject flash = new GameObject("Core Weapon Muzzle Flash");
            flash.transform.position = GetMuzzlePosition(direction);
            SpriteRenderer renderer = flash.AddComponent<SpriteRenderer>();
            renderer.sprite = PixelArtLibrary.GetIndustrialTile(69);
            renderer.color = color;
            renderer.sortingOrder = 31;
            flash.transform.localScale = new Vector3(scale, scale, 1f);
            Destroy(flash, 0.075f);
            PixelCombatFx.EmitMuzzle(flash.transform.position, direction, color, particleCount);
        }

        private void TryBindWeaponMount()
        {
            Transform visualRoot = transform.Find(PlayerVisualFactory.VisualRootName);
            Transform requestedMount = visualRoot != null
                ? visualRoot.Find(PlayerVisualFactory.WeaponMountName)
                : null;

            if (requestedMount == null)
            {
                if (weaponMount == null)
                {
                    GameObject fallback = new GameObject(PlayerVisualFactory.WeaponMountName);
                    fallback.transform.SetParent(transform, false);
                    fallback.transform.localPosition = new Vector3(0.26f, 0.02f, 0f);
                    weaponMount = fallback.transform;
                }
            }
            else
            {
                weaponMount = requestedMount;
            }

            if (heldWeaponRenderer != null && weaponMount != null && heldWeaponRenderer.transform.parent != weaponMount)
            {
                heldWeaponRenderer.transform.SetParent(weaponMount, true);
            }
        }

        private Vector2 GetMuzzlePosition(Vector2 direction)
        {
            Vector2 origin = weaponMount != null
                ? weaponMount.position
                : (Vector2)transform.position + new Vector2(0f, 0.06f);
            return origin + direction.normalized * CoreWeaponMuzzleDistance;
        }

        private Vector2 GetEjectionPosition(Vector2 direction)
        {
            Vector2 origin = weaponMount != null ? weaponMount.position : transform.position;
            return origin - direction.normalized * 0.04f + Vector2.up * 0.08f;
        }

        private void QueueReloadIfEmpty()
        {
            if (weapon != null && weapon.Magazine == 0 && weapon.Reserve > 0)
            {
                StartCoroutine(AutoReloadNextFrame());
            }
        }

        private IEnumerator AutoReloadNextFrame()
        {
            yield return null;
            BeginReload();
        }

        private void CompleteReload()
        {
            reloading = false;

            if (weapon == null)
            {
                return;
            }

            WeaponSpec spec = Spec;
            int needed = spec.MagazineSize - weapon.Magazine;
            int loaded = Mathf.Min(needed, weapon.Reserve);
            weapon.Magazine += loaded;
            weapon.Reserve -= loaded;
        }

        private void CancelReload()
        {
            reloading = false;
            reloadCompleteTime = 0f;
        }

        private void CancelCharge()
        {
            charging = false;
            chargeStartedAt = 0f;
        }

        private static Vector2 NormalizeDirection(Vector2 direction)
        {
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        }

        private static bool TriggerPressedThisFrame()
        {
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.LeftControl);
        }

        private static bool TriggerReleasedThisFrame()
        {
            return Input.GetMouseButtonUp(0) || Input.GetKeyUp(KeyCode.LeftControl);
        }
    }
}
