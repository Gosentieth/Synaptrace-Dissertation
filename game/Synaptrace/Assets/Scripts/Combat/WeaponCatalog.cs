using System;
using UnityEngine;

namespace Synaptrace.Combat
{
    [Serializable]
    public sealed class WeaponSpec
    {
        public WeaponSpec(
            string displayName,
            int magazineSize,
            int pickupReserve,
            int maxReserve,
            float reloadSeconds,
            float quickDamage,
            float quickRange,
            float quickSpreadDegrees,
            int quickPellets,
            float quickFireInterval,
            float quickRecoilImpulse,
            float chargeThresholdSeconds,
            float fullChargeSeconds,
            float boltMinDamage,
            float boltMaxDamage,
            float boltRange,
            int boltPenetration,
            int boltAmmoCost,
            float boltMinRecoilImpulse,
            float boltMaxRecoilImpulse)
        {
            DisplayName = displayName;
            MagazineSize = magazineSize;
            PickupReserve = pickupReserve;
            MaxReserve = maxReserve;
            ReloadSeconds = reloadSeconds;
            QuickDamage = quickDamage;
            QuickRange = quickRange;
            QuickSpreadDegrees = quickSpreadDegrees;
            QuickPellets = quickPellets;
            QuickFireInterval = quickFireInterval;
            QuickRecoilImpulse = quickRecoilImpulse;
            ChargeThresholdSeconds = chargeThresholdSeconds;
            FullChargeSeconds = fullChargeSeconds;
            BoltMinDamage = boltMinDamage;
            BoltMaxDamage = boltMaxDamage;
            BoltRange = boltRange;
            BoltPenetration = boltPenetration;
            BoltAmmoCost = boltAmmoCost;
            BoltMinRecoilImpulse = boltMinRecoilImpulse;
            BoltMaxRecoilImpulse = boltMaxRecoilImpulse;
        }

        public string DisplayName { get; }
        public int MagazineSize { get; }
        public int PickupReserve { get; }
        public int MaxReserve { get; }
        public float ReloadSeconds { get; }
        public float QuickDamage { get; }
        public float QuickRange { get; }
        public float QuickSpreadDegrees { get; }
        public int QuickPellets { get; }
        public float QuickFireInterval { get; }
        public float QuickRecoilImpulse { get; }
        public float ChargeThresholdSeconds { get; }
        public float FullChargeSeconds { get; }
        public float BoltMinDamage { get; }
        public float BoltMaxDamage { get; }
        public float BoltRange { get; }
        public int BoltPenetration { get; }
        public int BoltAmmoCost { get; }
        public float BoltMinRecoilImpulse { get; }
        public float BoltMaxRecoilImpulse { get; }

        public float ResolveBoltDamage(float charge01)
        {
            return Mathf.Lerp(BoltMinDamage, BoltMaxDamage, Mathf.Clamp01(charge01));
        }

        public float ResolveBoltRecoil(float charge01)
        {
            return Mathf.Lerp(BoltMinRecoilImpulse, BoltMaxRecoilImpulse, Mathf.Clamp01(charge01));
        }
    }

    public static class WeaponCatalog
    {
        public static readonly WeaponSpec Core = new WeaponSpec(
            "CORE WEAPON",
            12,
            36,
            72,
            1.55f,
            10f,
            12f,
            11f,
            7,
            0.3f,
            2.35f,
            0.42f,
            1.2f,
            80f,
            155f,
            42f,
            4,
            3,
            5.8f,
            8.6f);

        public static Color SignalColor => new Color(0.12f, 0.96f, 1f, 1f);
        public static Color BoltColor => new Color(1f, 0.14f, 0.62f, 1f);
    }
}
