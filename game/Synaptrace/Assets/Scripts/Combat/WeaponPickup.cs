using Synaptrace.Presentation;
using Synaptrace.UI;
using UnityEngine;

namespace Synaptrace.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class WeaponPickup : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float respawnSeconds = 12f;

        private Collider2D triggerCollider;
        private Transform visualRoot;
        private float respawnAt;
        private Vector3 visualStartPosition;

        public string WeaponName => WeaponCatalog.Core.DisplayName;
        public bool IsAvailable { get; private set; } = true;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider2D>();
            triggerCollider.isTrigger = true;
            EnsureVisual();
        }

        private void Update()
        {
            if (!IsAvailable)
            {
                if (Time.time >= respawnAt)
                {
                    SetAvailable(true);
                }

                return;
            }

            if (visualRoot != null)
            {
                visualRoot.localPosition = visualStartPosition + new Vector3(0f, Mathf.Sin(Time.time * 3.5f) * 0.08f, 0f);
                visualRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.8f) * 12f, 0f);
            }
        }

        public void Configure(float pickupRespawnSeconds = 12f)
        {
            respawnSeconds = Mathf.Max(1f, pickupRespawnSeconds);

            if (visualRoot != null)
            {
                Transform weaponSprite = visualRoot.Find("Weapon Sprite");
                SpriteRenderer renderer = weaponSprite != null ? weaponSprite.GetComponent<SpriteRenderer>() : null;

                if (renderer != null)
                {
                    renderer.sprite = PixelArtLibrary.GetCoreWeapon();
                }

                SpriteRenderer glow = visualRoot.GetComponent<SpriteRenderer>();

                if (glow != null)
                {
                    Color signal = WeaponCatalog.SignalColor;
                    glow.color = new Color(signal.r, signal.g, signal.b, 0.32f);
                }
            }
        }

        public bool TryCollect(PlayerWeaponController weapons)
        {
            if (!IsAvailable || weapons == null || !weapons.TryPickup(out string message))
            {
                return false;
            }

            PrototypeHUD hud = FindFirstObjectByType<PrototypeHUD>();

            if (hud != null)
            {
                hud.SetStatus(message + "  //  PICKUP RETURNS IN " + Mathf.CeilToInt(respawnSeconds) + "s");
            }

            SetAvailable(false);
            respawnAt = Time.time + respawnSeconds;
            PixelCombatFx.EmitPickup(transform.position, WeaponCatalog.SignalColor);
            return true;
        }

        public void UseSupplyCacheVisual()
        {
            var plate=visualRoot.Find("Weapon Sprite");
            var renderer=plate.GetComponent<SpriteRenderer>();
            renderer.sprite=Synaptrace.Player.OperatorShapes.Hex;
            renderer.color=new Color(.31f,.42f,.5f);
            plate.localScale=new Vector3(.57f,.38f,1);
            for(int i=0;i<3;i++)
            {
                var cell=new GameObject("Charge cell "+i);cell.transform.SetParent(plate,false);
                cell.transform.localPosition=new Vector3((i-1)*.25f,0,0);
                cell.transform.localScale=new Vector3(.15f,.62f,1);
                var sr=cell.AddComponent<SpriteRenderer>();sr.sprite=Synaptrace.Player.OperatorShapes.Hex;
                sr.color=WeaponCatalog.SignalColor;sr.sortingOrder=18;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCollect(other.GetComponentInParent<PlayerWeaponController>());
        }

        private void EnsureVisual()
        {
            if (visualRoot != null)
            {
                return;
            }

            GameObject root = new GameObject("Pixel Pickup Visual - Core Weapon");
            root.transform.SetParent(transform, false);
            visualRoot = root.transform;
            visualStartPosition = Vector3.zero;

            SpriteRenderer glow = root.AddComponent<SpriteRenderer>();
            glow.sprite = Synaptrace.World.WorldShapeLibrary.SoftGlow;
            Color signal = WeaponCatalog.SignalColor;
            glow.color = new Color(signal.r, signal.g, signal.b, 0.32f);
            glow.sortingOrder = 16;
            glow.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

            GameObject weapon = new GameObject("Weapon Sprite");
            weapon.transform.SetParent(root.transform, false);
            SpriteRenderer weaponRenderer = weapon.AddComponent<SpriteRenderer>();
            weaponRenderer.sprite = PixelArtLibrary.GetCoreWeapon();
            weaponRenderer.sortingOrder = 17;
            weapon.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
        }

        private void SetAvailable(bool available)
        {
            bool wasAvailable = IsAvailable;
            IsAvailable = available;

            if (triggerCollider != null)
            {
                triggerCollider.enabled = available;
            }

            if (visualRoot != null)
            {
                visualRoot.gameObject.SetActive(available);
            }

            if (available && !wasAvailable)
            {
                PixelCombatFx.EmitPickup(transform.position, WeaponCatalog.SignalColor);
            }
        }
    }
}
