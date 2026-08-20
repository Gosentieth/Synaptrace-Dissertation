using System;
using System.Collections.Generic;
using UnityEngine;

namespace Synaptrace.Combat
{
    [Serializable]
    public sealed class WeaponSpec
    {
        public WeaponSpec(
            WeaponType type,
            string displayName,
            int magazineSize,
            int pickupReserve,
            int maxReserve,
            float damage,
            float shotsPerSecond,
            float reloadSeconds,
            float range,
            float spreadDegrees,
            int pellets,
            bool automatic,
            int penetration)
        {
            Type = type;
            DisplayName = displayName;
            MagazineSize = magazineSize;
            PickupReserve = pickupReserve;
            MaxReserve = maxReserve;
            Damage = damage;
            ShotsPerSecond = shotsPerSecond;
            ReloadSeconds = reloadSeconds;
            Range = range;
            SpreadDegrees = spreadDegrees;
            Pellets = pellets;
            Automatic = automatic;
            Penetration = penetration;
        }

        public WeaponType Type { get; }
        public string DisplayName { get; }
        public int MagazineSize { get; }
        public int PickupReserve { get; }
        public int MaxReserve { get; }
        public float Damage { get; }
        public float ShotsPerSecond { get; }
        public float ReloadSeconds { get; }
        public float Range { get; }
        public float SpreadDegrees { get; }
        public int Pellets { get; }
        public bool Automatic { get; }
        public int Penetration { get; }
        public float FireInterval => 1f / Mathf.Max(0.01f, ShotsPerSecond);
    }

    public static class WeaponCatalog
    {
        private static readonly Dictionary<WeaponType, WeaponSpec> Specs = new Dictionary<WeaponType, WeaponSpec>
        {
            {
                WeaponType.Smg,
                new WeaponSpec(WeaponType.Smg, "SMG", 32, 96, 192, 11f, 12f, 1.15f, 21f, 3.2f, 1, true, 1)
            },
            {
                WeaponType.Lmg,
                new WeaponSpec(WeaponType.Lmg, "LMG", 64, 128, 256, 16f, 8.5f, 2.2f, 24f, 4.4f, 1, true, 1)
            },
            {
                WeaponType.HeavySniper,
                new WeaponSpec(WeaponType.HeavySniper, "HEAVY", 4, 12, 24, 115f, 0.9f, 2.35f, 48f, 0.15f, 1, false, 3)
            },
            {
                WeaponType.Shotgun,
                new WeaponSpec(WeaponType.Shotgun, "SHOTGUN", 8, 24, 48, 15f, 1.35f, 1.65f, 13f, 11f, 8, false, 1)
            }
        };

        public static WeaponSpec Get(WeaponType type)
        {
            return Specs[type];
        }

        public static Color GetSignalColor(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Smg:
                    return new Color(0.15f, 0.95f, 1f, 1f);
                case WeaponType.Lmg:
                    return new Color(1f, 0.58f, 0.08f, 1f);
                case WeaponType.HeavySniper:
                    return new Color(0.86f, 0.25f, 1f, 1f);
                case WeaponType.Shotgun:
                    return new Color(1f, 0.24f, 0.32f, 1f);
                default:
                    return Color.white;
            }
        }
    }
}
