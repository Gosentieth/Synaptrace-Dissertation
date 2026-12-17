using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Player;
using Synaptrace.Presentation;
using Synaptrace.World;
using UnityEngine;

namespace Synaptrace.Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class RushEnemyController : MonoBehaviour
    {
        private const float GroundCollisionSkin = 0.08f;

        public enum MotionState
        {
            Patrol,
            Alert,
            Run,
            Dash,
            Jump,
            AttackWindup,
            Attack,
            Recovery,
            Stunned
        }

        [Header("Movement")]
        [SerializeField] private float patrolHalfDistance = 1.2f;
        [SerializeField] private float patrolSpeed = 0.9f;
        [SerializeField] private float runSpeed = 3.2f;
        [SerializeField] private float runDuration = 0.55f;
        [SerializeField] private float dashSpeed = 5.8f;
        [SerializeField] private float dashDuration = 0.34f;
        [SerializeField] private float jumpHeight = 1.15f;
        [SerializeField] private float jumpDuration = 0.58f;

        [Header("Combat")]
        [SerializeField] private float detectionRange = 3.2f;
        [SerializeField] private float verticalDetectionTolerance = 1.7f;
        [SerializeField] private float alertDuration = 0.35f;
        [SerializeField] private float attackWindupDuration = 0.32f;
        [SerializeField] private float attackDuration = 0.2f;
        [SerializeField] private float attackRange = 1.1f;
        [SerializeField] private float recoveryDuration = 0.72f;
        [SerializeField] private float phaseStunDuration = 1.2f;
        [SerializeField] private string enemyName = "Corrupted Sentinel";
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Sentinel;

        private Rigidbody2D body;
        private BoxCollider2D contactCollider;
        private PlayerController player;
        private Transform visualRoot;
        private SpriteRenderer visualRenderer;
        private Color visualBaseColor = Color.white;
        private Vector3 visualBaseScale = Vector3.one;
        private Sprite[] cityFrames;

        public void UseCityFrames()
        {
            string strip = archetype == EnemyArchetype.SignalOrb ? "orb" : archetype.ToString().ToLowerInvariant();
            cityFrames = CitySprites.Load(strip, 8, 27f, archetype == EnemyArchetype.SignalOrb ? .5f : 0f);
            ConfigureVisualLayout();
        }
        private Vector3 visualGroundedPosition;
        private float patrolCenterX;
        private float fixedY;
        private float moveDirection = 1f;
        private float stateTimer;
        private float currentJumpDuration;
        private Vector2 jumpStart;
        private bool attackApplied;
        private bool isKilled;
        private int groundMask;
        private int activeAnimationFrame;
        private MotionState state = MotionState.Patrol;
        private float basePatrolSpeed;
        private float baseRunSpeed;
        private float baseDashSpeed;
        private float baseAlertDuration;
        private float baseWindupDuration;
        private float baseRecoveryDuration;
        private float requestedMovementMultiplier = 1f;
        private float requestedTimingMultiplier = 1f;

        public float AdaptiveMovementMultiplier { get; private set; } = 1f;
        public float AdaptiveTimingMultiplier { get; private set; } = 1f;

        public EnemyArchetype Archetype => archetype;
        public MotionState CurrentMotionState => state;
        public int ActiveAnimationFrame => activeAnimationFrame;
        public bool SupportsJump => archetype == EnemyArchetype.Skitter || archetype == EnemyArchetype.Sentinel;
        public bool IsGroundedToPlatform { get; private set; }

        private void Awake()
        {
            InitializeComponents();
            patrolCenterX = transform.position.x;
            fixedY = transform.position.y;
            CaptureAdaptiveBaseline();
        }

        private void Start()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }

            SnapToGround(transform.position.x);
            ConfigureVisualLayout();
        }

        private void Update()
        {
            UpdateVisuals();
        }

        private void FixedUpdate()
        {
            if(DeveloperSession.Instance?.FreezeEnemies==true) { body.linearVelocity=Vector2.zero;return; }
            if (isKilled)
            {
                return;
            }

            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }

            switch (state)
            {
                case MotionState.Patrol:
                    UpdatePatrol();
                    break;
                case MotionState.Alert:
                    UpdateAlert();
                    break;
                case MotionState.Run:
                    UpdateRun();
                    break;
                case MotionState.Dash:
                    UpdateDash();
                    break;
                case MotionState.Jump:
                    UpdateJump();
                    break;
                case MotionState.AttackWindup:
                    UpdateAttackWindup();
                    break;
                case MotionState.Attack:
                    UpdateAttack();
                    break;
                case MotionState.Recovery:
                    UpdateRecovery();
                    break;
                case MotionState.Stunned:
                    UpdateStunned();
                    break;
            }
        }

        public void Configure(PlayerController targetPlayer, Transform newVisualRoot)
        {
            Configure(targetPlayer, newVisualRoot, EnemyArchetype.Sentinel);
        }

        public void Configure(PlayerController targetPlayer, Transform newVisualRoot, EnemyArchetype newArchetype)
        {
            InitializeComponents();
            player = targetPlayer;
            visualRoot = newVisualRoot;
            archetype = newArchetype;
            patrolCenterX = transform.position.x;
            ApplyArchetypeProfile();
            CaptureAdaptiveBaseline();
            ApplyAdaptiveSettings();
            ConfigureVisualLayout();
            SnapToGround(transform.position.x);
        }

        public void SetKilled()
        {
            isKilled = true;

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>Bounded, idempotent combat pacing; takes effect between attack sequences.</summary>
        public void SetAdaptiveDifficulty(float movementMultiplier, float timingMultiplier)
        {
            if (float.IsNaN(movementMultiplier) || float.IsInfinity(movementMultiplier)
                || float.IsNaN(timingMultiplier) || float.IsInfinity(timingMultiplier)) return;
            requestedMovementMultiplier = Mathf.Clamp(movementMultiplier, 0.75f, 1.15f);
            requestedTimingMultiplier = Mathf.Clamp(timingMultiplier, 0.88f, 1.45f);
            if (state == MotionState.Patrol) ApplyAdaptiveSettings();
        }

        private void CaptureAdaptiveBaseline()
        {
            basePatrolSpeed = patrolSpeed;
            baseRunSpeed = runSpeed;
            baseDashSpeed = dashSpeed;
            baseAlertDuration = alertDuration;
            baseWindupDuration = attackWindupDuration;
            baseRecoveryDuration = recoveryDuration;
        }

        private void ApplyAdaptiveSettings()
        {
            AdaptiveMovementMultiplier = requestedMovementMultiplier;
            AdaptiveTimingMultiplier = requestedTimingMultiplier;
            patrolSpeed = basePatrolSpeed * AdaptiveMovementMultiplier;
            runSpeed = baseRunSpeed * AdaptiveMovementMultiplier;
            dashSpeed = baseDashSpeed * AdaptiveMovementMultiplier;
            alertDuration = baseAlertDuration * AdaptiveTimingMultiplier;
            attackWindupDuration = baseWindupDuration * AdaptiveTimingMultiplier;
            recoveryDuration = baseRecoveryDuration * AdaptiveTimingMultiplier;
        }

        private void InitializeComponents()
        {
            body ??= GetComponent<Rigidbody2D>();
            contactCollider ??= GetComponent<BoxCollider2D>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            groundMask = groundLayer >= 0 ? 1 << groundLayer : Physics2D.AllLayers;
        }

        private void UpdatePatrol()
        {
            if (CanDetectPlayer())
            {
                FacePlayer();
                EnterState(MotionState.Alert, alertDuration);
                return;
            }

            bool reachedBoundary = MoveGrounded(moveDirection * patrolSpeed, patrolHalfDistance);

            if (reachedBoundary)
            {
                moveDirection *= -1f;
            }
        }

        private void UpdateAlert()
        {
            FacePlayer();
            TickTimer();

            if (stateTimer > 0f)
            {
                return;
            }

            float verticalDifference = player != null ? player.transform.position.y - transform.position.y : 0f;

            if (SupportsJump && verticalDifference > 0.4f)
            {
                BeginJump();
                return;
            }

            EnterState(MotionState.Run, runDuration);
        }

        private void UpdateRun()
        {
            FacePlayer();
            TickTimer();
            bool stopped = MoveGrounded(moveDirection * runSpeed, patrolHalfDistance * 2.8f);

            if (IsPlayerInsideAttackRange(attackRange * 0.85f))
            {
                EnterState(MotionState.AttackWindup, attackWindupDuration);
                return;
            }

            if (stateTimer <= 0f || stopped)
            {
                EnterState(MotionState.Dash, dashDuration);
            }
        }

        private void UpdateDash()
        {
            TickTimer();
            bool stopped = MoveGrounded(moveDirection * dashSpeed, patrolHalfDistance * 3.2f);

            if (IsPlayerInsideAttackRange(attackRange) || stateTimer <= 0f || stopped)
            {
                EnterState(MotionState.AttackWindup, attackWindupDuration);
            }
        }

        private void BeginJump()
        {
            jumpStart = body != null ? body.position : (Vector2)transform.position;
            currentJumpDuration = Mathf.Max(0.2f, jumpDuration);
            EnterState(MotionState.Jump, currentJumpDuration);
            IsGroundedToPlatform = false;
        }

        private void UpdateJump()
        {
            TickTimer();
            float progress = 1f - stateTimer / Mathf.Max(0.01f, currentJumpDuration);
            progress = Mathf.Clamp01(progress);
            float horizontalTravel = moveDirection * runSpeed * currentJumpDuration * 0.72f * progress;
            float x = Mathf.Clamp(
                jumpStart.x + horizontalTravel,
                patrolCenterX - patrolHalfDistance * 3f,
                patrolCenterX + patrolHalfDistance * 3f);
            float y = jumpStart.y + Mathf.Sin(progress * Mathf.PI) * jumpHeight;
            body.MovePosition(new Vector2(x, y));

            if (stateTimer <= 0f)
            {
                SnapToGround(x);
                EnterState(MotionState.AttackWindup, attackWindupDuration);
            }
        }

        private void UpdateAttackWindup()
        {
            FacePlayer();
            TickTimer();

            if (stateTimer <= 0f)
            {
                EnterState(MotionState.Attack, attackDuration);
            }
        }

        private void UpdateAttack()
        {
            if (!attackApplied)
            {
                attackApplied = true;
                PerformAttack();
            }

            TickTimer();

            if (stateTimer <= 0f)
            {
                EnterState(MotionState.Recovery, recoveryDuration);
            }
        }

        private void UpdateRecovery()
        {
            TickTimer();

            if (stateTimer <= 0f)
            {
                EnterState(MotionState.Patrol, 0f);
                moveDirection *= -1f;
            }
        }

        private void UpdateStunned()
        {
            TickTimer();

            if (stateTimer <= 0f)
            {
                contactCollider.enabled = true;
                EnterState(MotionState.Recovery, recoveryDuration * 0.55f);
            }
        }

        private void TickTimer()
        {
            stateTimer = Mathf.Max(0f, stateTimer - Time.fixedDeltaTime);
        }

        private void EnterState(MotionState requestedState, float duration)
        {
            if (requestedState == MotionState.Patrol) ApplyAdaptiveSettings();
            state = requestedState;
            stateTimer = Mathf.Max(0f, duration);

            if (requestedState == MotionState.Attack)
            {
                attackApplied = false;
            }
        }

        private bool CanDetectPlayer()
        {
            if (player == null || !player.ControlsEnabled)
            {
                return false;
            }

            Vector2 difference = player.transform.position - transform.position;
            return Mathf.Abs(difference.x) <= detectionRange
                && Mathf.Abs(difference.y) <= verticalDetectionTolerance;
        }

        private void FacePlayer()
        {
            if (player != null && Mathf.Abs(player.transform.position.x - transform.position.x) > 0.05f)
            {
                moveDirection = player.transform.position.x < transform.position.x ? -1f : 1f;
            }
        }

        private bool MoveGrounded(float speed, float allowedHalfDistance)
        {
            float minimumX = patrolCenterX - allowedHalfDistance;
            float maximumX = patrolCenterX + allowedHalfDistance;
            float requestedX = body.position.x + speed * Time.fixedDeltaTime;
            float clampedX = Mathf.Clamp(requestedX, minimumX, maximumX);
            bool reachedBoundary = !Mathf.Approximately(requestedX, clampedX);

            if (archetype == EnemyArchetype.SignalOrb)
            {
                body.MovePosition(new Vector2(clampedX, fixedY));
                return reachedBoundary;
            }

            if (!TryGetGroundedBodyY(clampedX, out float groundedY))
            {
                return true;
            }

            if (Mathf.Abs(groundedY - fixedY) > 0.72f)
            {
                return true;
            }

            fixedY = groundedY;
            body.MovePosition(new Vector2(clampedX, fixedY));
            IsGroundedToPlatform = true;
            return reachedBoundary;
        }

        private void SnapToGround(float x)
        {
            Physics2D.SyncTransforms();

            if (!TryGetGroundTop(x, out float groundTop))
            {
                IsGroundedToPlatform = false;
                return;
            }

            float targetY = archetype == EnemyArchetype.SignalOrb
                ? groundTop + 0.78f
                : groundTop + contactCollider.size.y * 0.5f - contactCollider.offset.y + GroundCollisionSkin;
            fixedY = targetY;
            Vector2 groundedPosition = new Vector2(x, targetY);
            transform.position = new Vector3(groundedPosition.x, groundedPosition.y, transform.position.z);

            if (body != null)
            {
                body.position = groundedPosition;
            }

            IsGroundedToPlatform = archetype != EnemyArchetype.SignalOrb;
        }

        private bool TryGetGroundedBodyY(float x, out float groundedY)
        {
            if (!TryGetGroundTop(x, out float groundTop))
            {
                groundedY = fixedY;
                return false;
            }

            groundedY = groundTop + contactCollider.size.y * 0.5f - contactCollider.offset.y + GroundCollisionSkin;
            return true;
        }

        private bool TryGetGroundTop(float x, out float groundTop)
        {
            Vector2 origin = new Vector2(x, Mathf.Max(transform.position.y, fixedY) + 2.2f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 5.5f, groundMask);

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].collider.isTrigger)
                {
                    continue;
                }

                groundTop = hits[i].point.y;
                return true;
            }

            groundTop = 0f;
            return false;
        }

        private bool IsPlayerInsideAttackRange(float requestedRange)
        {
            if (player == null)
            {
                return false;
            }

            Vector2 difference = player.transform.position - transform.position;
            return Mathf.Abs(difference.x) <= requestedRange
                && Mathf.Abs(difference.y) <= Mathf.Max(1.05f, contactCollider.size.y);
        }

        private void PerformAttack()
        {
            if (player == null)
            {
                return;
            }

            Vector2 origin = visualRoot != null
                ? visualRoot.position + Vector3.up * (archetype == EnemyArchetype.Brute ? 0.55f : 0.28f)
                : transform.position;
            Vector2 direction = ((Vector2)player.transform.position - origin).normalized;
            bool ranged = archetype == EnemyArchetype.SignalOrb || archetype == EnemyArchetype.Sentinel;
            bool heavy = archetype == EnemyArchetype.Brute;
            PixelCombatFx.EmitEnemyAttack(origin, direction, heavy);

            if (ranged)
            {
                CreateAttackTracer(origin, player.transform.position, archetype == EnemyArchetype.SignalOrb);
            }

            if (IsPlayerInsideAttackRange(attackRange) && LevelManager.Instance != null)
            {
                player.GetComponent<PlayerVitality>()?.TakeDamage(heavy ? 26 : ranged ? 16 : 20,enemyName+" attack",false,direction);
            }
        }

        private static void CreateAttackTracer(Vector2 start, Vector2 end, bool orbAttack)
        {
            GameObject tracerObject = new GameObject(orbAttack ? "Signal Orb Attack Beam" : "Sentinel Attack Beam");
            LineRenderer line = tracerObject.AddComponent<LineRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            Material material = shader != null ? new Material(shader) : null;

            if (material != null)
            {
                line.sharedMaterial = material;
            }

            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = orbAttack ? 0.09f : 0.065f;
            line.endWidth = 0.018f;
            line.startColor = new Color(1f, 0.05f, 0.38f, 1f);
            line.endColor = new Color(1f, 0.36f, 0.06f, 0f);
            line.sortingOrder = 33;
            Destroy(tracerObject, 0.12f);

            if (material != null)
            {
                Destroy(material, 0.14f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if(DeveloperSession.Instance?.FreezeEnemies==true) return;
            if (isKilled)
            {
                return;
            }

            PlayerController contactedPlayer = other.GetComponentInParent<PlayerController>();

            if (contactedPlayer == null)
            {
                return;
            }

            if (contactedPlayer.IsPhasing)
            {
                BeginPhaseStun();
                return;
            }

            if (LevelManager.Instance != null)
            {
                contactedPlayer.GetComponent<PlayerVitality>()?.TakeDamage(14,enemyName+" contact",false,contactedPlayer.transform.position-transform.position);
            }
        }

        private void BeginPhaseStun()
        {
            EnterState(MotionState.Stunned, phaseStunDuration);
            contactCollider.enabled = false;
        }

        private void ConfigureVisualLayout()
        {
            if (visualRoot == null || contactCollider == null)
            {
                return;
            }

            float scale = cityFrames == null ? EnemyVisualFactory.GetVisualScale(archetype) : 1f;
            visualBaseScale = new Vector3(scale, scale, 1f);
            visualGroundedPosition = archetype == EnemyArchetype.SignalOrb
                ? Vector3.zero
                : new Vector3(0f, -contactCollider.size.y * 0.5f - GroundCollisionSkin, 0f);
            visualRoot.localScale = visualBaseScale;
            visualRoot.localPosition = visualGroundedPosition;
            visualRenderer = visualRoot.GetComponent<SpriteRenderer>();

            if (visualRenderer != null)
            {
                visualBaseColor = visualRenderer.color;
                visualRenderer.sprite = cityFrames == null ? PixelArtLibrary.GetEnemyFrame(archetype, 0) : cityFrames[0];
            }

            EnemyHealth health = GetComponent<EnemyHealth>();
            float healthBarHeight = archetype == EnemyArchetype.SignalOrb
                ? 0.72f
                : contactCollider.size.y * 0.5f + 0.32f;
            health?.ConfigureHealthBar(EnemyVisualFactory.GetHealthBarWidth(archetype), healthBarHeight);
        }

        private void UpdateVisuals()
        {
            if (visualRoot == null || visualRenderer == null)
            {
                return;
            }

            activeAnimationFrame = ResolveAnimationFrame();
            Sprite requestedSprite = cityFrames == null ? PixelArtLibrary.GetEnemyFrame(archetype, activeAnimationFrame) : cityFrames[activeAnimationFrame];

            if (requestedSprite != null)
            {
                visualRenderer.sprite = requestedSprite;
            }

            bool nativeFacesRight = cityFrames != null || archetype != EnemyArchetype.Sentinel || activeAnimationFrame >= 3;
            bool shouldFaceRight = moveDirection > 0f;
            visualRenderer.flipX = nativeFacesRight ? !shouldFaceRight : shouldFaceRight;
            visualRoot.localPosition = visualGroundedPosition;
            visualRoot.localScale = visualBaseScale;
            Color tint = visualBaseColor;

            if (archetype == EnemyArchetype.SignalOrb && state != MotionState.Dash)
            {
                float hover = Mathf.Round(Mathf.Sin(Time.time * 4.6f) * 0.045f * 36f) / 36f;
                visualRoot.localPosition += Vector3.up * hover;
            }

            if (state == MotionState.Alert || state == MotionState.AttackWindup)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 22f) * 0.055f;
                visualRoot.localScale = Vector3.Scale(visualBaseScale, new Vector3(pulse, pulse, 1f));
                tint = Color.Lerp(visualBaseColor, new Color(1f, 0.32f, 0.46f, 1f), 0.35f);
            }
            else if (state == MotionState.Stunned)
            {
                float flicker = 0.65f + Mathf.Sin(Time.time * 28f) * 0.18f;
                tint = new Color(0.42f, 0.95f, 1f, flicker);
            }

            visualRenderer.color = tint;
        }

        private int ResolveAnimationFrame()
        {
            switch (state)
            {
                case MotionState.Patrol:
                    if (archetype == EnemyArchetype.SignalOrb)
                    {
                        return Mathf.FloorToInt(Time.time * 3.5f) % 2;
                    }

                    return 1 + Mathf.FloorToInt(Time.time * (archetype == EnemyArchetype.Skitter ? 10f : 5.5f)) % 2;
                case MotionState.Run:
                    return 3;
                case MotionState.Dash:
                    return 4;
                case MotionState.Jump:
                    return 5;
                case MotionState.AttackWindup:
                    return archetype == EnemyArchetype.Brute ? 5 : 6;
                case MotionState.Attack:
                    return archetype == EnemyArchetype.Brute ? 6 : 7;
                case MotionState.Recovery:
                    return archetype == EnemyArchetype.Brute ? 7 : 0;
                default:
                    return 0;
            }
        }

        private void ApplyArchetypeProfile()
        {
            EnemyHealth health = GetComponent<EnemyHealth>();

            switch (archetype)
            {
                case EnemyArchetype.Skitter:
                    enemyName = "Neural Skitter";
                    patrolHalfDistance = 1.35f;
                    patrolSpeed = 1.7f;
                    runSpeed = 4.5f;
                    dashSpeed = 7.6f;
                    detectionRange = 3.6f;
                    alertDuration = 0.2f;
                    attackRange = 1f;
                    attackWindupDuration = 0.2f;
                    jumpHeight = 1.25f;
                    recoveryDuration = 0.48f;
                    health?.Configure(70f);
                    break;
                case EnemyArchetype.SignalOrb:
                    enemyName = "Corrupted Signal Orb";
                    patrolHalfDistance = 1.5f;
                    patrolSpeed = 1.15f;
                    runSpeed = 2.8f;
                    dashSpeed = 6.3f;
                    detectionRange = 4.5f;
                    alertDuration = 0.34f;
                    attackRange = 4.2f;
                    attackWindupDuration = 0.52f;
                    recoveryDuration = 0.72f;
                    health?.Configure(95f);
                    break;
                case EnemyArchetype.Brute:
                    enemyName = "Wreckage Brute";
                    patrolHalfDistance = 1.15f;
                    patrolSpeed = 0.62f;
                    runSpeed = 2.1f;
                    dashSpeed = 4.4f;
                    detectionRange = 3.5f;
                    alertDuration = 0.58f;
                    attackRange = 1.55f;
                    attackWindupDuration = 0.62f;
                    attackDuration = 0.3f;
                    recoveryDuration = 1.15f;
                    health?.Configure(320f);
                    break;
                default:
                    enemyName = "Corrupted Sentinel";
                    patrolHalfDistance = 1.4f;
                    patrolSpeed = 0.95f;
                    runSpeed = 3.3f;
                    dashSpeed = 5.7f;
                    detectionRange = 4.1f;
                    alertDuration = 0.4f;
                    attackRange = 4f;
                    attackWindupDuration = 0.48f;
                    recoveryDuration = 0.82f;
                    health?.Configure(145f);
                    break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.35f, 0.65f);
            Gizmos.DrawWireCube(
                transform.position,
                new Vector3(detectionRange * 2f, verticalDetectionTolerance * 2f, 0f));
        }
    }
}
