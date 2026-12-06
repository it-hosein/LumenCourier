using UnityEngine;

namespace Lumen
{
    [RequireComponent(typeof(Animator), typeof(CapsuleCollider2D))]
    public sealed class Courier : MonoBehaviour
    {
        public const float DashCooldown = 2.45f;
        private const float DashDuration = .29f;
        private const float LaunchVelocity = 9.6f;
        private const float RecoveryDuration = .85f;
        private const float PulseInterval = .46f;
        private static readonly int AirborneState = Animator.StringToHash("Airborne");
        private static readonly int DashState = Animator.StringToHash("Dashing");
        private static readonly int CrouchState = Animator.StringToHash("Crouching");
        private static readonly int FireState = Animator.StringToHash("Firing");
        private static readonly int HitState = Animator.StringToHash("Hit");
        private static readonly int DefeatFallState = Animator.StringToHash("DefeatFalling");
        private static readonly int DeathState = Animator.StringToHash("Dead");
        private static readonly int RunPace = Animator.StringToHash("RunPace");

        private Animator animator;
        private SpriteRenderer sprite;
        private float floor;
        private float startX;
        private float altitude;
        private float verticalSpeed;
        private float dashTime;
        private float cooldown;
        private float recovery;
        private float surgeX;
        private float jumpBuffer;
        private float pulseCooldown;
        private Vector2 uprightSize;
        private Vector2 uprightOffset;
        public CapsuleCollider2D Hitbox { get; private set; }
        public float Charge => Mathf.Clamp01(1f - cooldown / DashCooldown);
        public bool IsDashing => dashTime > 0;
        public bool IsRecovering => recovery > 0;
        public bool IsOnGround => altitude <= .001f;
        public bool IsCrouching { get; private set; }
        public Vector3 PulseOrigin => transform.position + new Vector3(.66f, IsCrouching ? .42f : 1f);

        private void Awake()
        {
            animator = GetComponent<Animator>();
            sprite = GetComponent<SpriteRenderer>();
            Hitbox = GetComponent<CapsuleCollider2D>();
            uprightSize = Hitbox.size;
            uprightOffset = Hitbox.offset;
        }

        public void Place(float x, float ground)
        {
            floor = ground;
            startX = x;
            transform.position = new Vector3(startX, floor, 0f);
        }

        public void QueueJump() => jumpBuffer = .12f;

        public bool Dash()
        {
            if (cooldown > 0f)
                return false;
            dashTime = DashDuration;
            cooldown = DashCooldown;
            SetCrouch(false);
            animator.SetBool(DashState, true);
            return true;
        }

        public void Recharge() => cooldown = Mathf.Max(0f, cooldown - .40f);

        public bool Tick(float dt, float gravity, float routeSpeed, bool crouchRequested)
        {
            cooldown = Mathf.Max(0f, cooldown - dt);
            pulseCooldown = Mathf.Max(0f, pulseCooldown - dt);
            recovery = Mathf.Max(0f, recovery - dt);
            dashTime = Mathf.Max(0f, dashTime - dt);
            surgeX = Mathf.MoveTowards(surgeX, IsDashing ? 1.7f : 0f, dt * (IsDashing ? 8.5f : 3.8f));

            var jumped = IsOnGround && jumpBuffer > 0f;
            if (jumped)
            {
                jumpBuffer = 0f;
                verticalSpeed = LaunchVelocity;
            }
            jumpBuffer = Mathf.Max(0f, jumpBuffer - dt);
            if (jumped || !IsOnGround)
            {
                verticalSpeed -= gravity * dt * (IsDashing ? .36f : 1f);
                altitude = Mathf.Max(0f, altitude + verticalSpeed * dt);
                if (IsOnGround)
                    verticalSpeed = 0f;
            }

            transform.position = new Vector3(startX + surgeX, floor + altitude, 0f);
            var pace = Mathf.Lerp(.94f, 1.30f, Mathf.InverseLerp(6.7f, 15f, routeSpeed));
            animator.SetFloat(RunPace, pace);
            animator.SetBool(AirborneState, !IsOnGround);
            animator.SetBool(DashState, IsDashing);
            SetCrouch(crouchRequested && IsOnGround && !IsDashing);
            sprite.color = recovery > .02f && Mathf.FloorToInt(recovery * 24f) % 2 == 0
                ? new Color(1f, .52f, .42f, .52f)
                : Color.white;
            return jumped;
        }

        private void SetCrouch(bool value)
        {
            if (IsCrouching == value)
                return;
            IsCrouching = value;
            Hitbox.size = value ? new Vector2(.84f, .66f) : uprightSize;
            Hitbox.offset = value ? new Vector2(.20f, .34f) : uprightOffset;
            animator.SetBool(CrouchState, value);
        }

        public bool FirePulse()
        {
            if (pulseCooldown > 0f)
                return false;
            pulseCooldown = PulseInterval;
            if (!IsCrouching && !IsDashing && !IsRecovering)
                animator.SetTrigger(FireState);
            return true;
        }

        public void Hit()
        {
            recovery = RecoveryDuration;
            animator.SetTrigger(HitState);
        }

        public void HoldPose()
        {
            sprite.color = Color.white;
            animator.speed = 0f;
        }

        public void BeginDefeat()
        {
            sprite.color = Color.white;
            dashTime = 0f;
            jumpBuffer = 0f;
            animator.SetBool(DashState, false);
            animator.ResetTrigger(HitState);
            animator.ResetTrigger(FireState);
            SetCrouch(false);
            if (IsOnGround)
            {
                LandDefeat();
                return;
            }

            verticalSpeed = Mathf.Min(verticalSpeed, -1.6f);
            animator.SetBool(DefeatFallState, true);
        }

        public bool TickDefeat(float dt, float gravity)
        {
            if (IsOnGround)
                return true;
            verticalSpeed -= gravity * dt;
            altitude = Mathf.Max(0f, altitude + verticalSpeed * dt);
            var position = transform.position;
            position.y = floor + altitude;
            transform.position = position;
            if (!IsOnGround)
                return false;
            LandDefeat();
            return true;
        }

        private void LandDefeat()
        {
            altitude = 0f;
            verticalSpeed = 0f;
            var position = transform.position;
            position.y = floor;
            transform.position = position;
            animator.SetBool(AirborneState, false);
            animator.SetBool(DefeatFallState, false);
            animator.SetBool(DeathState, true);
        }
    }
}
