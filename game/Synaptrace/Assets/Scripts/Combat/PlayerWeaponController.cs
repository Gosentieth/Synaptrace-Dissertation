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
            public WeaponInstance(WeaponType type, int magazine, int reserve)
            {
                Type = type;
                Magazine = magazine;
                Reserve = reserve;
            }

            public WeaponType Type;
            public int Magazine;
            public int Reserve;
        }

        private readonly WeaponInstance[] slots = new WeaponInstance[2];
        private PlayerController player;
        private SpriteRenderer heldWeaponRenderer;
        private Transform weaponMount;
        private int activeSlot;
        private float nextFireTime;
        private float reloadCompleteTime;
        private float recoilTimeRemaining;
        private float recoilDuration;
        private bool reloading;
        private Vector2 lastAimDirection = Vector2.right;

        public int ActiveSlot => activeSlot;
        public bool IsReloading => reloading;
        public int OccupiedSlotCount => (slots[0] != null ? 1 : 0) + (slots[1] != null ? 1 : 0);
        public WeaponType ActiveWeaponType => ActiveWeapon != null ? ActiveWeapon.Type : WeaponType.Smg;
        public string ActiveWeaponName => ActiveWeapon != null ? WeaponCatalog.Get(ActiveWeapon.Type).DisplayName : "UNARMED";
        public int MagazineAmmo => ActiveWeapon != null ? ActiveWeapon.Magazine : 0;
        public int ReserveAmmo => ActiveWeapon != null ? ActiveWeapon.Reserve : 0;
        public string ReloadStatus => reloading ? "RELOADING" : string.Empty;
        public Transform WeaponMount => weaponMount;
        public bool HeldWeaponIsAnchored => heldWeaponRenderer != null
            && weaponMount != null
            && heldWeaponRenderer.transform.parent == weaponMount;
        private WeaponInstance ActiveWeapon => slots[Mathf.Clamp(activeSlot, 0, slots.Length - 1)];

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            CreateHeldWeaponVisual();
            GiveStartingSmg();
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
                return;
            }

            ReadSwitchInput();

            if (Input.GetKeyDown(KeyCode.R))
            {
                BeginReload();
            }

            WeaponInstance weapon = ActiveWeapon;

            if (weapon == null)
            {
                return;
            }

            WeaponSpec spec = WeaponCatalog.Get(weapon.Type);
            bool wantsFire = spec.Automatic
                ? Input.GetMouseButton(0) || Input.GetKey(KeyCode.LeftControl)
                : Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.LeftControl);

            if (wantsFire)
            {
                TryFire(lastAimDirection);
            }
        }

        public bool HasWeapon(WeaponType type)
        {
            return (slots[0] != null && slots[0].Type == type)
                || (slots[1] != null && slots[1].Type == type);
        }

        public string GetSlotName(int slotIndex)
        {
            int requested = Mathf.Clamp(slotIndex, 0, slots.Length - 1);
            return slots[requested] != null ? WeaponCatalog.Get(slots[requested].Type).DisplayName : "EMPTY";
        }

        public bool TryPickup(WeaponType type, out string message)
        {
            WeaponSpec spec = WeaponCatalog.Get(type);

            for (int i = 0; i < slots.Length; i++)
            {
                WeaponInstance existing = slots[i];

                if (existing == null || existing.Type != type)
                {
                    continue;
                }

                int previousReserve = existing.Reserve;
                existing.Reserve = Mathf.Min(spec.MaxReserve, existing.Reserve + spec.PickupReserve);
                message = existing.Reserve > previousReserve
                    ? spec.DisplayName + " AMMO +" + (existing.Reserve - previousReserve)
                    : spec.DisplayName + " AMMO FULL";
                return existing.Reserve > previousReserve;
            }

            int targetSlot = slots[0] == null ? 0 : (slots[1] == null ? 1 : activeSlot);
            slots[targetSlot] = new WeaponInstance(type, spec.MagazineSize, spec.PickupReserve);
            activeSlot = targetSlot;
            CancelReload();
            UpdateHeldWeaponVisual();
            message = spec.DisplayName + " ACQUIRED";
            return true;
        }

        public void SelectSlot(int slotIndex)
        {
            int requested = Mathf.Clamp(slotIndex, 0, slots.Length - 1);

            if (slots[requested] == null || requested == activeSlot)
            {
                return;
            }

            activeSlot = requested;
            CancelReload();
            UpdateHeldWeaponVisual();
        }

        public bool TryFire(Vector2 direction)
        {
            WeaponInstance weapon = ActiveWeapon;

            if (weapon == null || reloading || Time.time < nextFireTime)
            {
                return false;
            }

            if (weapon.Magazine <= 0)
            {
                BeginReload();
                return false;
            }

            WeaponSpec spec = WeaponCatalog.Get(weapon.Type);
            Vector2 normalizedDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            weapon.Magazine--;
            nextFireTime = Time.time + spec.FireInterval;
            recoilDuration = Mathf.Clamp(spec.FireInterval * 0.8f, 0.045f, 0.11f);
            recoilTimeRemaining = recoilDuration;

            for (int pellet = 0; pellet < spec.Pellets; pellet++)
            {
                float spread = spec.Pellets > 1
                    ? Random.Range(-spec.SpreadDegrees, spec.SpreadDegrees)
                    : Random.Range(-spec.SpreadDegrees * 0.5f, spec.SpreadDegrees * 0.5f);
                Vector2 shotDirection = Quaternion.Euler(0f, 0f, spread) * normalizedDirection;
                ResolveHitscan(spec, shotDirection);
            }

            CreateMuzzleFlash(normalizedDirection, WeaponCatalog.GetSignalColor(weapon.Type));
            PixelCombatFx.EmitShell(
                GetEjectionPosition(normalizedDirection),
                normalizedDirection,
                weapon.Type == WeaponType.Lmg ? 2 : 1);

            if (weapon.Magazine == 0 && weapon.Reserve > 0)
            {
                StartCoroutine(AutoReloadNextFrame());
            }

            return true;
        }

        public bool BeginReload()
        {
            WeaponInstance weapon = ActiveWeapon;

            if (weapon == null || reloading || weapon.Reserve <= 0)
            {
                return false;
            }

            WeaponSpec spec = WeaponCatalog.Get(weapon.Type);

            if (weapon.Magazine >= spec.MagazineSize)
            {
                return false;
            }

            reloading = true;
            reloadCompleteTime = Time.time + spec.ReloadSeconds;
            return true;
        }

        public void CompleteReloadImmediatelyForTests()
        {
            CompleteReload();
        }

        private void GiveStartingSmg()
        {
            WeaponSpec spec = WeaponCatalog.Get(WeaponType.Smg);
            slots[0] = new WeaponInstance(WeaponType.Smg, spec.MagazineSize, spec.PickupReserve);
            activeSlot = 0;
            UpdateHeldWeaponVisual();
        }

        private void ReadSwitchInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                SelectSlot(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                SelectSlot(1);
            }
            else if (Input.GetKeyDown(KeyCode.Q) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f)
            {
                SelectSlot(activeSlot == 0 ? 1 : 0);
            }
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
                lastAimDirection = requested.normalized;
                player?.FaceAimDirection(lastAimDirection.x);
            }
        }

        private void CreateHeldWeaponVisual()
        {
            GameObject visual = new GameObject("Held Pixel Weapon");
            visual.transform.SetParent(transform, false);
            heldWeaponRenderer = visual.AddComponent<SpriteRenderer>();
            heldWeaponRenderer.sortingOrder = PlayerVisualFactory.PlayerSortingOrder - 1;
            TryBindWeaponMount();
        }

        private void UpdateHeldWeaponVisual()
        {
            if (heldWeaponRenderer == null)
            {
                return;
            }

            TryBindWeaponMount();

            WeaponInstance weapon = ActiveWeapon;
            heldWeaponRenderer.enabled = weapon != null;

            if (weapon == null)
            {
                return;
            }

            heldWeaponRenderer.sprite = PixelArtLibrary.GetWeapon(weapon.Type);
            Vector2 direction = lastAimDirection.sqrMagnitude > 0.001f ? lastAimDirection : Vector2.right;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float recoil = recoilDuration > 0f ? Mathf.Clamp01(recoilTimeRemaining / recoilDuration) * 0.055f : 0f;
            Vector3 mountPosition = weaponMount != null
                ? weaponMount.position
                : transform.position + new Vector3(0f, 0.06f, 0f);
            heldWeaponRenderer.transform.position = mountPosition - (Vector3)(direction * recoil);
            heldWeaponRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float scale = GetWeaponVisualScale(weapon.Type);
            heldWeaponRenderer.transform.localScale = new Vector3(scale, direction.x < 0f ? -scale : scale, 1f);
        }

        private void ResolveHitscan(WeaponSpec spec, Vector2 direction)
        {
            Vector2 origin = GetMuzzlePosition(direction);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, spec.Range, Physics2D.AllLayers);
            HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
            int penetrationsRemaining = Mathf.Max(1, spec.Penetration);
            Vector2 tracerEnd = origin + direction * spec.Range;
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
                    health.TakeDamage(spec.Damage, hit.point, direction);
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

            CreateTracer(origin, tracerEnd, WeaponCatalog.GetSignalColor(spec.Type));

            if (impacted)
            {
                PixelCombatFx.EmitImpact(tracerEnd, WeaponCatalog.GetSignalColor(spec.Type), -direction);
            }
        }

        private void CreateTracer(Vector2 start, Vector2 end, Color color)
        {
            GameObject tracer = new GameObject("Pixel Tracer");
            LineRenderer line = tracer.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = 0.045f;
            line.endWidth = 0.015f;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.sortingOrder = 30;
            Destroy(tracer, 0.055f);
        }

        private void CreateMuzzleFlash(Vector2 direction, Color color)
        {
            GameObject flash = new GameObject("Pixel Muzzle Flash");
            flash.transform.position = GetMuzzlePosition(direction);
            SpriteRenderer renderer = flash.AddComponent<SpriteRenderer>();
            renderer.sprite = PixelArtLibrary.GetIndustrialTile(69);
            renderer.color = color;
            renderer.sortingOrder = 31;
            flash.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            Destroy(flash, 0.06f);
            PixelCombatFx.EmitMuzzle(
                flash.transform.position,
                direction,
                color,
                ActiveWeapon != null && ActiveWeapon.Type == WeaponType.Shotgun ? 3 : 1);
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
            return origin + direction.normalized * GetWeaponMuzzleDistance(ActiveWeaponType);
        }

        private Vector2 GetEjectionPosition(Vector2 direction)
        {
            Vector2 origin = weaponMount != null ? weaponMount.position : transform.position;
            return origin - direction.normalized * 0.04f + Vector2.up * 0.08f;
        }

        private static float GetWeaponVisualScale(WeaponType type)
        {
            return type switch
            {
                WeaponType.Smg => 0.46f,
                WeaponType.Lmg => 0.49f,
                WeaponType.HeavySniper => 0.52f,
                WeaponType.Shotgun => 0.5f,
                _ => 0.48f
            };
        }

        private static float GetWeaponMuzzleDistance(WeaponType type)
        {
            return type switch
            {
                WeaponType.Smg => 0.34f,
                WeaponType.Lmg => 0.45f,
                WeaponType.HeavySniper => 0.56f,
                WeaponType.Shotgun => 0.48f,
                _ => 0.4f
            };
        }

        private IEnumerator AutoReloadNextFrame()
        {
            yield return null;
            BeginReload();
        }

        private void CompleteReload()
        {
            WeaponInstance weapon = ActiveWeapon;
            reloading = false;

            if (weapon == null)
            {
                return;
            }

            WeaponSpec spec = WeaponCatalog.Get(weapon.Type);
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
    }
}
