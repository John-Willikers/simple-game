using UnityEngine;
using UnityEngine.InputSystem;

namespace SimpleGame
{
    /// <summary>WASD movement, mouse look, gravity and cursor locking.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        const float MaxPitch = 85f;

        [SerializeField] Transform view;
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float degreesPerPixel = 0.1f;

        CharacterController body;
        bool inputEnabled = true;
        float pitch;
        float fallSpeed;

        /// <summary>Turning this off also frees the cursor, so the player can use a screen on top of the game.</summary>
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                inputEnabled = value;
                SetCursorLocked(value);
            }
        }

        public bool CursorLocked { get; private set; }

        /// <summary>Whether key presses and mouse movement should reach the game right now.</summary>
        public bool AcceptsInput => inputEnabled && CursorLocked;

        void Awake() => body = GetComponent<CharacterController>();

        void Start() => SetCursorLocked(inputEnabled);

        void OnDestroy() => SetCursorLocked(false);

        void Update()
        {
            UpdateCursor();
            if (AcceptsInput)
                Look();
            Move();
        }

        void UpdateCursor()
        {
            if (!inputEnabled)
                return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);
        }

        void Look()
        {
            if (Mouse.current == null)
                return;
            var turn = Mouse.current.delta.ReadValue() * degreesPerPixel;
            transform.Rotate(0f, turn.x, 0f);
            pitch = Mathf.Clamp(pitch - turn.y, -MaxPitch, MaxPitch);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            // The small push while grounded keeps CharacterController.isGrounded steady.
            fallSpeed = body.isGrounded ? -1f : fallSpeed + Physics.gravity.y * Time.deltaTime;

            var walk = AcceptsInput ? ReadWalkDirection() * walkSpeed : Vector3.zero;
            body.Move((walk + Vector3.up * fallSpeed) * Time.deltaTime);
        }

        Vector3 ReadWalkDirection()
        {
            var keys = Keyboard.current;
            if (keys == null)
                return Vector3.zero;
            var right = keys.dKey.ReadValue() - keys.aKey.ReadValue();
            var ahead = keys.wKey.ReadValue() - keys.sKey.ReadValue();
            return Vector3.ClampMagnitude(transform.right * right + transform.forward * ahead, 1f);
        }

        void SetCursorLocked(bool locked)
        {
            CursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
