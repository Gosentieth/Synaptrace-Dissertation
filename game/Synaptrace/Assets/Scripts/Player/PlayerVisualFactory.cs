using System;
using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.Player
{
    public static class PlayerVisualFactory
    {
        public const string VisualRootName = "Visual Root - Protagonist";
        public const string SpriteObjectName = "Protagonist Sprite";
        public const string WeaponMountName = "Weapon Grip Mount";
        public const string MainSpriteResourcePath = "Synaptrace/Pixel/synaptrace-signal-android-action-sheet";
        public const bool ArtworkNativeFacesRight = true;
        public const int PlayerSortingOrder = 20;

        public static GameObject Create(Transform parent, PlayerController controller)
        {
            Sprite idleSprite = PixelArtLibrary.GetPlayerFrame(0);

            if (idleSprite == null)
            {
                throw new InvalidOperationException(
                    "Could not load the protagonist sprite from Resources/" + MainSpriteResourcePath + ".");
            }

            GameObject visualRoot = new GameObject(VisualRootName);
            visualRoot.transform.SetParent(parent, false);

            GameObject spriteObject = new GameObject(SpriteObjectName);
            spriteObject.transform.SetParent(visualRoot.transform, false);
            spriteObject.transform.localPosition = new Vector3(0f, -0.095f, 0f);

            SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = idleSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = PlayerSortingOrder;

            GameObject weaponMountObject = new GameObject(WeaponMountName);
            weaponMountObject.transform.SetParent(visualRoot.transform, false);
            weaponMountObject.transform.localPosition = new Vector3(0.27f, -0.085f, 0f);

            PlayerVisualAnimator visualAnimator = visualRoot.AddComponent<PlayerVisualAnimator>();
            visualAnimator.ConfigurePixelSprites(
                controller,
                renderer,
                CreateRunFrames(),
                CreateActionFrames(),
                weaponMountObject.transform,
                ArtworkNativeFacesRight);
            return visualRoot;
        }

        private static Sprite[] CreateRunFrames()
        {
            Sprite[] frames = new Sprite[8];

            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = PixelArtLibrary.GetPlayerRunFrame(i);
            }

            return frames;
        }

        private static Sprite[] CreateActionFrames()
        {
            Sprite[] frames = new Sprite[8];

            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = PixelArtLibrary.GetPlayerActionFrame(i);
            }

            return frames;
        }
    }
}
