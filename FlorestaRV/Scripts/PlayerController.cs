using UnityEngine;

namespace FlorestaRV
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Referências")]
        public Transform cameraPivot;

        [Header("Movimento")]
        public float walkSpeed = 5f;
        public float runSpeed = 8.5f;
        public float groundAcceleration = 60f;
        public float airAcceleration = 25f;

        [Header("Pulo")]
        public float jumpHeight = 1.6f;
        public float gravity = -22f;
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.15f;

        [Header("Câmera")]
        public float lookSensitivity = 2f;
        public float minPitch = -85f;
        public float maxPitch = 85f;

        [HideInInspector] public bool inputEnabled = true;

        public bool IsGrounded { get; private set; }

        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float pitch;
        float yaw;
        float lastGroundedTime = -10f;
        float lastJumpPressedTime = -10f;
        MovingPlatform currentPlatform;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            // 1) Acompanha a plataforma em que estava pisando
            if (currentPlatform != null)
            {
                controller.Move(currentPlatform.LastDelta);
            }
            currentPlatform = null;

            // 2) Olhar com o mouse (só quando o cursor está preso)
            if (inputEnabled && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = InputBridge.Look() * lookSensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // 3) Chão
            IsGrounded = controller.isGrounded;
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }

            // 4) Movimento horizontal
            Vector2 input = inputEnabled ? InputBridge.Move() : Vector2.zero;
            Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
            wishDir = Vector3.ClampMagnitude(wishDir, 1f);
            float speed = (inputEnabled && InputBridge.Run()) ? runSpeed : walkSpeed;
            float accel = IsGrounded ? groundAcceleration : airAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDir * speed, accel * dt);

            // 5) Pulo com buffer e coyote time
            if (inputEnabled && InputBridge.JumpPressed()) lastJumpPressedTime = Time.time;

            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            bool wantsJump = Time.time - lastJumpPressedTime <= jumpBufferTime;
            if (canJump && wantsJump)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                if (GameManager.Instance != null) GameManager.Instance.PlayJumpSound();
            }

            // 6) Gravidade e movimento final
            verticalVelocity += gravity * dt;
            Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
            CollisionFlags flags = controller.Move(motion * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f; // bateu a cabeça
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Pisou numa plataforma móvel? Guardamos para acompanhar o movimento dela.
            if (hit.normal.y > 0.5f)
            {
                var platform = hit.collider.GetComponentInParent<MovingPlatform>();
                if (platform != null) currentPlatform = platform;
            }
        }

        public void Launch(float upwardSpeed)
        {
            verticalVelocity = upwardSpeed;
            lastGroundedTime = -10f;
        }

        public void Teleport(Vector3 position, float yawDegrees)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            yaw = yawDegrees;
            pitch = 0f;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            currentPlatform = null;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
