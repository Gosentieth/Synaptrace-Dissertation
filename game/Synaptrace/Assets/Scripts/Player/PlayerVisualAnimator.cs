using System.Collections.Generic;
using Synaptrace.Presentation;
using UnityEngine;

namespace Synaptrace.Player
{
    public sealed class PlayerVisualAnimator : MonoBehaviour
    {
        public enum VisualState
        {
            Idle,
            Run,
            Jump,
            Fall,
            Land,
            WallSlide,
            WallJump,
            Phase,
            Disabled
        }

        [SerializeField] private PlayerController controller;
        [SerializeField] private float idleFrequency = 3f;
        [SerializeField] private float runFrequency = 14f;
        [SerializeField] private float landingDuration = 0.14f;
        [SerializeField] private bool usesAuthoredSprite;
        [SerializeField] private SpriteRenderer authoredSpriteRenderer;
        [SerializeField] private Animator authoredSpriteAnimator;
        [SerializeField] private Sprite authoredStaticSprite;
        [SerializeField] private bool authoredSpriteNativeFacesRight = true;
        [SerializeField] private bool usesPixelSpriteSet;
        [SerializeField] private Sprite[] pixelRunSprites;
        [SerializeField] private Sprite[] pixelActionSprites;
        [SerializeField] private Transform weaponMount;

        private readonly Dictionary<Transform, int> partIndices = new Dictionary<Transform, int>();
        private Transform[] parts;
        private Vector3[] basePositions;
        private Quaternion[] baseRotations;
        private Vector3[] baseScales;
        private SpriteRenderer[] renderers;
        private Color[] baseColors;
        private Vector3 rootBasePosition;
        private Quaternion rootBaseRotation;
        private Vector3 rootBaseScale;
        private Transform cape;
        private Transform ponytail;
        private Transform body;
        private Transform helmet;
        private Transform leftShoulder;
        private Transform rightShoulder;
        private Transform leftArm;
        private Transform rightArm;
        private Transform leftForearm;
        private Transform rightForearm;
        private Transform leftLeg;
        private Transform rightLeg;
        private Transform leftLowerLeg;
        private Transform rightLowerLeg;
        private Transform leftBoot;
        private Transform rightBoot;
        private Transform waist;
        private Transform leftHipGuard;
        private Transform rightHipGuard;
        private Transform core;
        private Transform phaseAura;
        private SpriteRenderer phaseAuraRenderer;
        private float runCycle;
        private float landingTimeRemaining;
        private bool groundStateInitialized;
        private bool wasGrounded;
        private bool visualsCached;
        private int activePixelFrame;
        private bool activePixelFrameIsRun;
        private Vector3 currentPixelSpriteOffset;

        private static readonly float[] RunGroundingOffsets =
        {
            -0.03f,
            -0.06f,
            -0.03f,
            -0.04f,
            -0.025f,
            -0.035f,
            -0.02f,
            -0.04f
        };

        private static readonly float[] ActionGroundingOffsets =
        {
            -0.095f,
            -0.095f,
            -0.095f,
            -0.095f,
            -0.095f,
            -0.14f,
            -0.15f,
            -0.14f
        };

        private static readonly Vector2[] RunGripOffsets =
        {
            new Vector2(0.27f, -0.01f),
            new Vector2(0.26f, -0.01f),
            new Vector2(0.17f, -0.02f),
            new Vector2(0.15f, -0.02f),
            new Vector2(0.27f, -0.01f),
            new Vector2(0.26f, -0.01f),
            new Vector2(0.18f, -0.02f),
            new Vector2(0.15f, -0.02f)
        };

        private static readonly Vector2[] ActionGripOffsets =
        {
            new Vector2(0.29f, 0.01f),
            new Vector2(0.25f, 0f),
            new Vector2(0.26f, -0.02f),
            new Vector2(0.20f, -0.05f),
            new Vector2(0.28f, -0.06f),
            new Vector2(0.26f, -0.15f),
            new Vector2(0.27f, -0.19f),
            new Vector2(0.20f, -0.02f)
        };

        public VisualState CurrentState { get; private set; }
        public bool UsesAuthoredSprite => usesAuthoredSprite;
        public SpriteRenderer AuthoredSpriteRenderer => authoredSpriteRenderer;
        public Sprite AuthoredStaticSprite => authoredStaticSprite;
        public bool AuthoredSpriteNativeFacesRight => authoredSpriteNativeFacesRight;
        public bool UsesPixelSpriteSet => usesPixelSpriteSet;
        public int PixelRunFrameCount => pixelRunSprites != null ? pixelRunSprites.Length : 0;
        public int PixelActionFrameCount => pixelActionSprites != null ? pixelActionSprites.Length : 0;
        public int ActivePixelFrame => activePixelFrame;
        public bool ActivePixelFrameIsRun => activePixelFrameIsRun;
        public Transform WeaponMount => weaponMount;

        public const string IdleAnimatorParameter = "IsIdle";

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<PlayerController>();
            }

            RestorePixelSpritesIfNeeded();

            CacheVisuals();
        }

        private void LateUpdate()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<PlayerController>();
            }

            if (controller == null)
            {
                return;
            }

            CacheVisuals();
            UpdateLandingState();
            VisualState previousState = CurrentState;
            CurrentState = ResolveState();

            if (CurrentState == VisualState.Run && previousState != VisualState.Run)
            {
                runCycle = 0f;
            }

            if (usesAuthoredSprite)
            {
                ApplyAuthoredSpritePresentation();
                return;
            }

            ResetVisuals();

            ApplyState(CurrentState);
            ApplyRendererFeedback(CurrentState);
        }

        public void Configure(PlayerController newController)
        {
            controller = newController;
            CacheVisuals();
        }

        public void ConfigureAuthoredSprite(
            PlayerController newController,
            SpriteRenderer spriteRenderer,
            Animator spriteAnimator,
            Sprite staticSprite,
            bool nativeFacesRight)
        {
            controller = newController;
            authoredSpriteRenderer = spriteRenderer;
            authoredSpriteAnimator = spriteAnimator;
            authoredStaticSprite = staticSprite;
            authoredSpriteNativeFacesRight = nativeFacesRight;
            usesAuthoredSprite = spriteRenderer != null;
            CacheVisuals();

            if (authoredSpriteRenderer != null)
            {
                authoredSpriteRenderer.sprite = authoredStaticSprite;
                authoredSpriteRenderer.flipX = ResolveSpriteFlipX(
                    controller != null ? controller.FacingDirection : 1f,
                    authoredSpriteNativeFacesRight,
                    authoredSpriteRenderer.flipX);
            }
        }

        public void ConfigurePixelSprites(
            PlayerController newController,
            SpriteRenderer spriteRenderer,
            Sprite[] runSprites,
            Sprite[] actionSprites,
            Transform newWeaponMount,
            bool nativeFacesRight)
        {
            controller = newController;
            authoredSpriteRenderer = spriteRenderer;
            authoredStaticSprite = actionSprites != null && actionSprites.Length > 0 ? actionSprites[0] : null;
            authoredSpriteNativeFacesRight = nativeFacesRight;
            pixelRunSprites = runSprites;
            pixelActionSprites = actionSprites;
            weaponMount = newWeaponMount;
            usesPixelSpriteSet = true;
            usesAuthoredSprite = spriteRenderer != null;
            CacheVisuals();

            if (authoredSpriteRenderer != null)
            {
                authoredSpriteRenderer.sprite = authoredStaticSprite;
            }
        }

        public static bool ResolveSpriteFlipX(float facingDirection, bool nativeFacesRight, bool currentFlipX, float deadZone = 0.1f)
        {
            if (Mathf.Abs(facingDirection) <= Mathf.Max(0f, deadZone))
            {
                return currentFlipX;
            }

            bool shouldFaceRight = facingDirection > 0f;
            return nativeFacesRight ? !shouldFaceRight : shouldFaceRight;
        }

        public static bool ShouldPlayIdleAnimation(VisualState state)
        {
            return state == VisualState.Idle;
        }

        public static int ResolveIdlePixelFrame(float animationTime)
        {
            // The generated action sheet contains full gameplay poses rather than a
            // registered idle cycle. Holding frame zero prevents the silhouette,
            // feet, and weapon grip from snapping while the player is stationary.
            return 0;
        }

        private void CacheVisuals()
        {
            if (visualsCached)
            {
                return;
            }

            rootBasePosition = transform.localPosition;
            rootBaseRotation = transform.localRotation;
            rootBaseScale = transform.localScale;

            Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
            parts = new Transform[Mathf.Max(0, allTransforms.Length - 1)];
            basePositions = new Vector3[parts.Length];
            baseRotations = new Quaternion[parts.Length];
            baseScales = new Vector3[parts.Length];

            int partIndex = 0;

            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform part = allTransforms[i];

                if (part == transform)
                {
                    continue;
                }

                parts[partIndex] = part;
                basePositions[partIndex] = part.localPosition;
                baseRotations[partIndex] = part.localRotation;
                baseScales[partIndex] = part.localScale;
                partIndices[part] = partIndex;
                partIndex++;
            }

            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                baseColors[i] = renderers[i].color;
            }

            cape = FindPart("Crimson Tech Cape");
            ponytail = FindPart("Knight Ponytail");
            body = FindPart("Knight Armour Body");
            helmet = FindPart("Knight Helmet");
            leftShoulder = FindPart("Left Shoulder Plate");
            rightShoulder = FindPart("Right Shoulder Plate");
            leftArm = FindPart("Left Arm Rig");
            rightArm = FindPart("Right Arm Rig");
            leftForearm = FindPart("Left Forearm Rig");
            rightForearm = FindPart("Right Forearm Rig");
            leftLeg = FindPart("Left Leg Rig");
            rightLeg = FindPart("Right Leg Rig");
            leftLowerLeg = FindPart("Left Lower Leg Rig");
            rightLowerLeg = FindPart("Right Lower Leg Rig");
            leftBoot = FindPart("Left Armoured Boot");
            rightBoot = FindPart("Right Armoured Boot");
            waist = FindPart("Waist Guard");
            leftHipGuard = FindPart("Left Hip Guard");
            rightHipGuard = FindPart("Right Hip Guard");
            core = FindPart("Chest Energy Core");
            phaseAura = FindPart("Phase Aura");
            phaseAuraRenderer = phaseAura != null ? phaseAura.GetComponent<SpriteRenderer>() : null;
            visualsCached = true;
        }

        private Transform FindPart(string partName)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].name == partName)
                {
                    return parts[i];
                }
            }

            return null;
        }

        private void UpdateLandingState()
        {
            bool grounded = controller.IsGrounded;

            if (!groundStateInitialized)
            {
                wasGrounded = grounded;
                groundStateInitialized = true;
                return;
            }

            if (grounded && !wasGrounded)
            {
                landingTimeRemaining = Mathf.Max(0.01f, landingDuration);
            }
            else
            {
                landingTimeRemaining = Mathf.Max(0f, landingTimeRemaining - Time.deltaTime);
            }

            wasGrounded = grounded;
        }

        private void ResetVisuals()
        {
            transform.localPosition = rootBasePosition;
            transform.localRotation = rootBaseRotation;
            transform.localScale = new Vector3(
                Mathf.Abs(rootBaseScale.x) * controller.FacingDirection,
                rootBaseScale.y,
                rootBaseScale.z);

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].localPosition = basePositions[i];
                parts[i].localRotation = baseRotations[i];
                parts[i].localScale = baseScales[i];
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = baseColors[i];
            }
        }

        private VisualState ResolveState()
        {
            if (!controller.ControlsEnabled)
            {
                return VisualState.Disabled;
            }

            if (controller.IsPhasing)
            {
                return VisualState.Phase;
            }

            if (controller.IsWallJumping)
            {
                return VisualState.WallJump;
            }

            if (controller.IsWallSliding)
            {
                return VisualState.WallSlide;
            }

            if (!controller.IsGrounded)
            {
                return controller.CurrentVelocity.y > 0.15f ? VisualState.Jump : VisualState.Fall;
            }

            if (landingTimeRemaining > 0f)
            {
                return VisualState.Land;
            }

            return Mathf.Abs(controller.CurrentVelocity.x) > 0.15f ? VisualState.Run : VisualState.Idle;
        }

        private void ApplyState(VisualState state)
        {
            float time = Time.time;

            switch (state)
            {
                case VisualState.Idle:
                    ApplyIdle(time);
                    break;
                case VisualState.Run:
                    ApplyRun();
                    break;
                case VisualState.Jump:
                    ApplyJump();
                    break;
                case VisualState.Fall:
                    ApplyFall();
                    break;
                case VisualState.Land:
                    ApplyLand();
                    break;
                case VisualState.WallSlide:
                    ApplyWallSlide();
                    break;
                case VisualState.WallJump:
                    ApplyWallJump();
                    break;
                case VisualState.Phase:
                    ApplyPhase(time);
                    break;
                case VisualState.Disabled:
                    ApplyDisabled(time);
                    break;
            }
        }

        private void ApplyIdle(float time)
        {
            float breath = Mathf.Sin(time * idleFrequency);
            SetRootPose(breath * 0.018f, 0f, 1f, 1f + breath * 0.012f);
            PosePart(cape, new Vector3(0f, breath * 0.01f, 0f), -4f + breath * 2f, Vector3.one);
            PosePart(ponytail, Vector3.zero, -8f + breath * 3f, Vector3.one);
            PosePart(body, Vector3.zero, 0f, new Vector3(1f + breath * 0.008f, 1f, 1f));
            PosePart(helmet, new Vector3(0f, breath * 0.004f, 0f), -breath * 0.5f, Vector3.one);
            PosePart(leftArm, Vector3.zero, breath * 1.2f, Vector3.one);
            PosePart(rightArm, Vector3.zero, -breath * 1.2f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -7f + breath, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 7f - breath, Vector3.one);
            PosePart(leftHipGuard, Vector3.zero, breath, Vector3.one);
            PosePart(rightHipGuard, Vector3.zero, -breath, Vector3.one);
            PosePart(core, Vector3.zero, 0f, Vector3.one * (1f + breath * 0.06f));
        }

        private void ApplyRun()
        {
            float speedRatio = Mathf.Clamp(Mathf.Abs(controller.CurrentVelocity.x) / 7f, 0.7f, 1.25f);
            runCycle += Time.deltaTime * runFrequency * speedRatio;
            float stride = Mathf.Sin(runCycle);
            float bounce = Mathf.Abs(stride) * 0.035f;
            float leftKneeBend = Mathf.Max(0f, -stride) * 34f;
            float rightKneeBend = Mathf.Max(0f, stride) * 34f;

            SetRootPose(bounce, -2.5f * controller.FacingDirection + stride * 0.6f, 1f, 1f);
            PosePart(leftLeg, Vector3.zero, stride * 27f, Vector3.one);
            PosePart(rightLeg, Vector3.zero, -stride * 27f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, leftKneeBend, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, rightKneeBend, Vector3.one);
            PosePart(leftBoot, new Vector3(0f, Mathf.Max(0f, -stride) * 0.02f, 0f), -leftKneeBend * 0.45f, Vector3.one);
            PosePart(rightBoot, new Vector3(0f, Mathf.Max(0f, stride) * 0.02f, 0f), -rightKneeBend * 0.45f, Vector3.one);
            PosePart(leftArm, Vector3.zero, -stride * 24f, Vector3.one);
            PosePart(rightArm, Vector3.zero, stride * 24f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -10f - Mathf.Max(0f, stride) * 22f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 10f + Mathf.Max(0f, -stride) * 22f, Vector3.one);
            PosePart(body, Vector3.zero, stride * 1.2f, Vector3.one);
            PosePart(helmet, Vector3.zero, -stride * 0.8f, Vector3.one);
            PosePart(cape, Vector3.zero, -13f - Mathf.Abs(stride) * 5f, Vector3.one);
            PosePart(ponytail, Vector3.zero, -18f - Mathf.Abs(stride) * 5f, Vector3.one);
            PosePart(leftShoulder, new Vector3(0f, stride * 0.015f, 0f), 0f, Vector3.one);
            PosePart(rightShoulder, new Vector3(0f, -stride * 0.015f, 0f), 0f, Vector3.one);
            PosePart(leftHipGuard, Vector3.zero, stride * 3f, Vector3.one);
            PosePart(rightHipGuard, Vector3.zero, -stride * 3f, Vector3.one);
        }

        private void ApplyJump()
        {
            SetRootPose(0.025f, -3f * controller.FacingDirection, 0.96f, 1.04f);
            PosePart(leftArm, Vector3.zero, -38f, Vector3.one);
            PosePart(rightArm, Vector3.zero, -26f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -24f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, -18f, Vector3.one);
            PosePart(leftLeg, new Vector3(0.02f, 0.025f, 0f), 18f, Vector3.one);
            PosePart(rightLeg, new Vector3(-0.015f, 0.015f, 0f), -13f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 44f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 29f, Vector3.one);
            PosePart(leftBoot, new Vector3(0.02f, 0.015f, 0f), -18f, Vector3.one);
            PosePart(rightBoot, new Vector3(-0.015f, 0.01f, 0f), -12f, Vector3.one);
            PosePart(leftShoulder, new Vector3(0f, 0.015f, 0f), -7f, Vector3.one);
            PosePart(rightShoulder, new Vector3(0f, 0.01f, 0f), -5f, Vector3.one);
            PosePart(leftHipGuard, Vector3.zero, 8f, Vector3.one);
            PosePart(rightHipGuard, Vector3.zero, -6f, Vector3.one);
            PosePart(cape, Vector3.zero, 12f, Vector3.one);
            PosePart(ponytail, Vector3.zero, 18f, Vector3.one);
        }

        private void ApplyFall()
        {
            SetRootPose(0f, 3f * controller.FacingDirection, 1.02f, 0.98f);
            PosePart(leftArm, Vector3.zero, -52f, Vector3.one);
            PosePart(rightArm, Vector3.zero, 48f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -18f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 18f, Vector3.one);
            PosePart(leftLeg, new Vector3(-0.015f, 0f, 0f), 13f, Vector3.one);
            PosePart(rightLeg, new Vector3(0.015f, 0f, 0f), -13f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 18f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 13f, Vector3.one);
            PosePart(leftBoot, new Vector3(-0.015f, 0f, 0f), -7f, Vector3.one);
            PosePart(rightBoot, new Vector3(0.015f, 0f, 0f), 7f, Vector3.one);
            PosePart(helmet, Vector3.zero, 2f, Vector3.one);
            PosePart(leftHipGuard, Vector3.zero, -6f, Vector3.one);
            PosePart(rightHipGuard, Vector3.zero, 6f, Vector3.one);
            PosePart(cape, Vector3.zero, 22f, Vector3.one);
            PosePart(ponytail, Vector3.zero, 27f, Vector3.one);
        }

        private void ApplyLand()
        {
            float normalizedTime = Mathf.Clamp01(landingTimeRemaining / Mathf.Max(0.01f, landingDuration));
            float impact = Mathf.Sin(normalizedTime * Mathf.PI * 0.5f);

            SetRootPose(-0.035f * impact, 0f, 1f + impact * 0.075f, 1f - impact * 0.1f);
            PosePart(leftArm, Vector3.zero, 12f * impact, Vector3.one);
            PosePart(rightArm, Vector3.zero, -12f * impact, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -14f * impact, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 14f * impact, Vector3.one);
            PosePart(leftLeg, new Vector3(-0.01f * impact, 0.015f * impact, 0f), -7f * impact, Vector3.one);
            PosePart(rightLeg, new Vector3(0.01f * impact, 0.015f * impact, 0f), 7f * impact, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 24f * impact, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 24f * impact, Vector3.one);
            PosePart(waist, Vector3.zero, 0f, new Vector3(1f + impact * 0.04f, 1f - impact * 0.05f, 1f));
            PosePart(cape, Vector3.zero, 10f * impact, Vector3.one);
            PosePart(ponytail, Vector3.zero, 14f * impact, Vector3.one);
        }

        private void ApplyWallSlide()
        {
            SetRootPose(0f, -7f * controller.FacingDirection, 0.98f, 1.02f);
            PosePart(leftArm, Vector3.zero, -58f, Vector3.one);
            PosePart(rightArm, Vector3.zero, 18f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -18f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 35f, Vector3.one);
            PosePart(leftLeg, new Vector3(0.015f, 0.015f, 0f), 22f, Vector3.one);
            PosePart(rightLeg, new Vector3(-0.01f, 0f, 0f), -8f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 45f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 20f, Vector3.one);
            PosePart(leftBoot, new Vector3(0.02f, 0.01f, 0f), -18f, Vector3.one);
            PosePart(rightBoot, new Vector3(-0.01f, 0f, 0f), -8f, Vector3.one);
            PosePart(leftShoulder, new Vector3(0f, 0.015f, 0f), -8f, Vector3.one);
            PosePart(cape, Vector3.zero, 28f, Vector3.one);
            PosePart(ponytail, Vector3.zero, 34f, Vector3.one);
        }

        private void ApplyWallJump()
        {
            SetRootPose(0.02f, 11f * controller.FacingDirection, 1.08f, 0.94f);
            PosePart(leftArm, Vector3.zero, 48f, Vector3.one);
            PosePart(rightArm, Vector3.zero, -35f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, 18f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, -20f, Vector3.one);
            PosePart(leftLeg, new Vector3(0.02f, 0.03f, 0f), -28f, Vector3.one);
            PosePart(rightLeg, new Vector3(-0.02f, 0.02f, 0f), 20f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 55f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 38f, Vector3.one);
            PosePart(leftBoot, new Vector3(0.025f, 0.015f, 0f), -22f, Vector3.one);
            PosePart(rightBoot, new Vector3(-0.02f, 0.01f, 0f), -15f, Vector3.one);
            PosePart(cape, Vector3.zero, -25f, Vector3.one);
            PosePart(ponytail, Vector3.zero, -32f, Vector3.one);
        }

        private void ApplyPhase(float time)
        {
            float shimmer = Mathf.Sin(time * 45f) * 0.012f;
            SetRootPose(shimmer, 0f, 1.2f, 0.82f);
            PosePart(leftArm, Vector3.zero, -68f, Vector3.one);
            PosePart(rightArm, Vector3.zero, -62f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -12f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, -10f, Vector3.one);
            PosePart(leftLeg, new Vector3(0f, 0.015f, 0f), -12f, Vector3.one);
            PosePart(rightLeg, new Vector3(0f, -0.005f, 0f), -7f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 8f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 5f, Vector3.one);
            PosePart(cape, new Vector3(-0.08f, 0f, 0f), -32f, new Vector3(1.25f, 0.8f, 1f));
            PosePart(ponytail, new Vector3(-0.06f, 0f, 0f), -38f, new Vector3(1.2f, 0.85f, 1f));
            PosePart(phaseAura, Vector3.zero, 0f, new Vector3(1.28f, 0.92f, 1f));
        }

        private void ApplyDisabled(float time)
        {
            float pulse = Mathf.Sin(time * 4f) * 0.01f;
            SetRootPose(-0.035f + pulse, 5f * controller.FacingDirection, 1f, 0.96f);
            PosePart(leftArm, Vector3.zero, 8f, Vector3.one);
            PosePart(rightArm, Vector3.zero, -8f, Vector3.one);
            PosePart(leftForearm, Vector3.zero, -16f, Vector3.one);
            PosePart(rightForearm, Vector3.zero, 16f, Vector3.one);
            PosePart(leftLeg, Vector3.zero, -5f, Vector3.one);
            PosePart(rightLeg, Vector3.zero, 5f, Vector3.one);
            PosePart(leftLowerLeg, Vector3.zero, 12f, Vector3.one);
            PosePart(rightLowerLeg, Vector3.zero, 12f, Vector3.one);
            PosePart(helmet, new Vector3(0f, -0.01f, 0f), 4f, Vector3.one);
            PosePart(cape, Vector3.zero, 12f, new Vector3(1f, 0.92f, 1f));
            PosePart(ponytail, Vector3.zero, 16f, Vector3.one);
        }

        private void ApplyRendererFeedback(VisualState state)
        {
            if (state == VisualState.Phase)
            {
                Color phaseTint = new Color(0.18f, 0.95f, 1f, 1f);

                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer renderer = renderers[i];

                    if (renderer == phaseAuraRenderer)
                    {
                        renderer.color = new Color(0.18f, 0.95f, 1f, 0.52f);
                        continue;
                    }

                    Color color = Color.Lerp(baseColors[i], phaseTint, 0.42f);
                    color.a = Mathf.Min(baseColors[i].a, 0.52f);
                    renderer.color = color;
                }
            }
            else if (state == VisualState.Disabled)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Color color = baseColors[i];
                    color.a *= 0.72f;
                    renderers[i].color = color;
                }
            }
        }

        private void ApplyAuthoredSpritePresentation()
        {
            if (authoredSpriteRenderer == null)
            {
                return;
            }

            authoredSpriteRenderer.flipX = ResolveSpriteFlipX(
                controller.FacingDirection,
                authoredSpriteNativeFacesRight,
                authoredSpriteRenderer.flipX);

            if (usesPixelSpriteSet)
            {
                ApplyPixelSpritePresentation();
                return;
            }

            bool shouldPlayIdle = ShouldPlayIdleAnimation(CurrentState);

            if (authoredSpriteAnimator != null)
            {
                authoredSpriteAnimator.SetBool(IdleAnimatorParameter, shouldPlayIdle);
            }

            if ((!shouldPlayIdle || authoredSpriteRenderer.sprite == null) && authoredStaticSprite != null)
            {
                authoredSpriteRenderer.sprite = authoredStaticSprite;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = baseColors[i];
            }

            ApplyRendererFeedback(CurrentState);
        }

        private void ApplyPixelSpritePresentation()
        {
            RestorePixelSpritesIfNeeded();
            Sprite requestedSprite = GetActionSprite(0);
            int requestedFrame = 0;
            bool requestedRunFrame = false;

            switch (CurrentState)
            {
                case VisualState.Run:
                    float speedRatio = Mathf.Clamp(Mathf.Abs(controller.CurrentVelocity.x) / 9f, 0.72f, 1.3f);
                    runCycle += Time.deltaTime * runFrequency * speedRatio;
                    requestedFrame = Mathf.FloorToInt(runCycle) % 8;
                    requestedSprite = GetRunSprite(requestedFrame);
                    requestedRunFrame = true;
                    break;
                case VisualState.Jump:
                case VisualState.WallJump:
                    requestedFrame = controller.CurrentVelocity.y > 3f ? 2 : 3;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.Fall:
                    requestedFrame = 4;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.Land:
                    requestedFrame = 5;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.WallSlide:
                    requestedFrame = 4;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.Phase:
                    requestedFrame = 6;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.Disabled:
                    requestedFrame = 7;
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
                case VisualState.Idle:
                    requestedFrame = ResolveIdlePixelFrame(Time.time);
                    requestedSprite = GetActionSprite(requestedFrame);
                    break;
            }

            activePixelFrame = requestedFrame;
            activePixelFrameIsRun = requestedRunFrame;
            authoredSpriteRenderer.sprite = requestedSprite != null ? requestedSprite : GetActionSprite(0);
            UpdatePixelSpriteGrounding(requestedRunFrame, requestedFrame);
            authoredSpriteRenderer.color = CurrentState == VisualState.Phase
                ? new Color(0.45f, 1f, 1f, 0.65f)
                : (CurrentState == VisualState.Disabled ? new Color(0.65f, 0.7f, 0.78f, 0.72f) : Color.white);

            float rotation = 0f;
            float xScale = 1f;
            float yScale = 1f;

            if (CurrentState == VisualState.Land)
            {
                xScale = 1.04f;
                yScale = 0.96f;
            }
            else if (CurrentState == VisualState.Phase)
            {
                xScale = 1.12f;
                yScale = 0.9f;
            }
            else if (CurrentState == VisualState.WallSlide)
            {
                rotation = -7f * controller.FacingDirection;
            }

            transform.localPosition = rootBasePosition;
            transform.localRotation = rootBaseRotation * Quaternion.Euler(0f, 0f, rotation);
            transform.localScale = new Vector3(rootBaseScale.x * xScale, rootBaseScale.y * yScale, rootBaseScale.z);
            UpdateWeaponMount(requestedRunFrame, requestedFrame);
        }

        private void RestorePixelSpritesIfNeeded()
        {
            if (!usesPixelSpriteSet)
            {
                return;
            }

            if (pixelRunSprites == null || pixelRunSprites.Length != 8 || pixelRunSprites[0] == null)
            {
                pixelRunSprites = new Sprite[8];

                for (int i = 0; i < pixelRunSprites.Length; i++)
                {
                    pixelRunSprites[i] = PixelArtLibrary.GetPlayerRunFrame(i);
                }
            }

            if (pixelActionSprites == null || pixelActionSprites.Length != 8 || pixelActionSprites[0] == null)
            {
                pixelActionSprites = new Sprite[8];

                for (int i = 0; i < pixelActionSprites.Length; i++)
                {
                    pixelActionSprites[i] = PixelArtLibrary.GetPlayerActionFrame(i);
                }
            }

            if (weaponMount == null)
            {
                weaponMount = transform.Find(PlayerVisualFactory.WeaponMountName);

                if (weaponMount == null)
                {
                    GameObject mountObject = new GameObject(PlayerVisualFactory.WeaponMountName);
                    mountObject.transform.SetParent(transform, false);
                    weaponMount = mountObject.transform;
                }
            }

            authoredStaticSprite = GetActionSprite(0);

            if (authoredSpriteRenderer != null)
            {
                authoredSpriteRenderer.sprite = authoredStaticSprite;
            }
        }

        private Sprite GetRunSprite(int index)
        {
            return pixelRunSprites != null && pixelRunSprites.Length > 0
                ? pixelRunSprites[Mathf.Clamp(index, 0, pixelRunSprites.Length - 1)]
                : null;
        }

        private Sprite GetActionSprite(int index)
        {
            return pixelActionSprites != null && pixelActionSprites.Length > 0
                ? pixelActionSprites[Mathf.Clamp(index, 0, pixelActionSprites.Length - 1)]
                : null;
        }

        private void UpdateWeaponMount(bool usesRunFrame, int frameIndex)
        {
            if (weaponMount == null)
            {
                return;
            }

            Vector2[] offsets = usesRunFrame ? RunGripOffsets : ActionGripOffsets;
            Vector2 grip = offsets[Mathf.Clamp(frameIndex, 0, offsets.Length - 1)];
            float facing = controller != null ? Mathf.Sign(controller.FacingDirection) : 1f;
            weaponMount.localPosition = new Vector3(
                grip.x * facing,
                grip.y + currentPixelSpriteOffset.y,
                0f);
            weaponMount.localRotation = Quaternion.identity;
            weaponMount.localScale = Vector3.one;
        }

        private void UpdatePixelSpriteGrounding(bool usesRunFrame, int frameIndex)
        {
            float[] offsets = usesRunFrame ? RunGroundingOffsets : ActionGroundingOffsets;
            float y = offsets[Mathf.Clamp(frameIndex, 0, offsets.Length - 1)];
            currentPixelSpriteOffset = new Vector3(0f, y, 0f);

            if (authoredSpriteRenderer != null)
            {
                authoredSpriteRenderer.transform.localPosition = currentPixelSpriteOffset;
            }
        }

        private void SetRootPose(float yOffset, float rotationDegrees, float xScale, float yScale)
        {
            transform.localPosition = rootBasePosition + new Vector3(0f, yOffset, 0f);
            transform.localRotation = rootBaseRotation * Quaternion.Euler(0f, 0f, rotationDegrees);
            transform.localScale = new Vector3(
                Mathf.Abs(rootBaseScale.x) * controller.FacingDirection * xScale,
                rootBaseScale.y * yScale,
                rootBaseScale.z);
        }

        private void PosePart(Transform part, Vector3 offset, float rotationDegrees, Vector3 scaleMultiplier)
        {
            if (part == null || !partIndices.TryGetValue(part, out int index))
            {
                return;
            }

            part.localPosition = basePositions[index] + offset;
            part.localRotation = baseRotations[index] * Quaternion.Euler(0f, 0f, rotationDegrees);
            part.localScale = Vector3.Scale(baseScales[index], scaleMultiplier);
        }
    }
}
