using System;
using CommonHouse.Interface;
using UnityEngine;

namespace CommonHouse.Player
{
    /// <summary>
    /// Small legacy-input first-person controller for the outpost blockout.
    /// Tests replace native input before their first frame, so they do not read
    /// from or change the host pointer.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonMovement : MonoBehaviour
    {
        private const float GroundedVelocity = -2f;
        private const float Gravity = -20f;

        [SerializeField, Min(0.01f)] private float movementSpeed = 3.5f;
        [Tooltip("Degrees per legacy mouse axis. Configure this in the Inspector until an options menu exists.")]
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 2f;
        [SerializeField] private Transform viewTransform;
        [SerializeField] private bool headBobEnabled;
        [SerializeField] private bool cameraShakeEnabled;

        private CharacterController characterController;
        private IFirstPersonInput inputSource;
        private bool readsNativeInput = true;
        private bool menuOpen;
        private bool modalInputOwner;
        private float pitch;
        private float verticalVelocity;

        public float MovementSpeed
        {
            get => movementSpeed;
            set => movementSpeed = Mathf.Max(0.01f, value);
        }

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Max(0.01f, value);
        }

        public bool InvertLook { get; set; }
        public bool HeadBobEnabled => headBobEnabled;
        public bool CameraShakeEnabled => cameraShakeEnabled;
        public bool MenuOpen => menuOpen;
        public bool HasModalInputOwner => modalInputOwner;
        public bool PointerCaptured => Cursor.lockState == CursorLockMode.Locked && Cursor.visible == false;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            inputSource = new LegacyFirstPersonInput();
            readsNativeInput = !Application.isBatchMode &&
                !string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal);
            if (viewTransform == null) viewTransform = transform;
        }

        private void Update()
        {
            if (!readsNativeInput) return;
            if (!modalInputOwner && Input.GetKeyDown(KeyCode.Escape)) SetMenuOpen(!menuOpen);
            if (!menuOpen) CapturePointer();
            Tick(inputSource.Read(), Time.deltaTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && readsNativeInput) SetMenuOpen(true);
        }

        private void OnDisable()
        {
            if (readsNativeInput) ReleasePointer();
        }

        private void OnDestroy()
        {
            if (readsNativeInput) ReleasePointer();
        }

        /// <summary>Integrates one deterministic input frame for local tests.</summary>
        public void Tick(FirstPersonInputFrame frame, float deltaTime)
        {
            if (menuOpen || deltaTime <= 0f) return;

            var moveInput = Vector2.ClampMagnitude(frame.Move, 1f);
            var localMove = new Vector3(moveInput.x, 0f, moveInput.y);
            var worldMove = transform.TransformDirection(localMove) * movementSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = GroundedVelocity;
            verticalVelocity += Gravity * deltaTime;
            worldMove.y = verticalVelocity;
            characterController.Move(worldMove * deltaTime);

            transform.Rotate(Vector3.up, frame.Look.x * mouseSensitivity, Space.World);
            pitch = Mathf.Clamp(pitch - frame.Look.y * mouseSensitivity * (InvertLook ? -1f : 1f), -85f, 85f);
            viewTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>
        /// Replaces legacy hardware input. Supplying a test source guarantees
        /// automatic tests leave the operating-system pointer untouched.
        /// </summary>
        public void SetInputSource(IFirstPersonInput source)
        {
            if (readsNativeInput) ReleasePointer();
            inputSource = source ?? throw new ArgumentNullException(nameof(source));
            readsNativeInput = false;
        }

        public void RestoreNativeInput()
        {
            inputSource = new LegacyFirstPersonInput();
            readsNativeInput = true;
        }

        public void SetViewTransform(Transform value)
        {
            viewTransform = value != null ? value : transform;
            pitch = NormalizePitch(viewTransform.localEulerAngles.x);
        }

        /// <summary>Turns the view towards a point by at most this many degrees, as when somebody starts speaking.</summary>
        public void TurnToward(Vector3 point, float degrees)
        {
            var direction = point - viewTransform.position;
            if (direction.sqrMagnitude < 0.0001f) return;
            var goal = Quaternion.LookRotation(direction).eulerAngles;
            // Ease in as the target gets close, so the turn settles instead of stopping dead.
            var yaw = Mathf.DeltaAngle(transform.eulerAngles.y, goal.y);
            var tilt = Mathf.DeltaAngle(pitch, goal.x);
            var share = Mathf.Min(1f, degrees / Mathf.Max(1f, new Vector2(yaw, tilt).magnitude));
            transform.Rotate(Vector3.up, yaw * share * 0.5f, Space.World);
            pitch = Mathf.Clamp(pitch + tilt * share * 0.5f, -85f, 85f);
            viewTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Moves back from a point by at most this far, until it is at the given distance or something is in the way.</summary>
        public void StepBack(Vector3 point, float distance, float most)
        {
            var away = transform.position - point;
            away.y = 0f;
            var gap = away.magnitude;
            if (gap >= distance || most <= 0f) return;
            characterController.Move((gap > 0.05f ? away / gap : -transform.forward) * Mathf.Min(most, distance - gap));
        }

        /// <summary>Puts the player somewhere else, facing a heading. The view is level, or tilted down by this many degrees.</summary>
        public void Place(Vector3 position, float heading, float tilt = 0f)
        {
            var wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, heading, 0f));
            characterController.enabled = wasEnabled;
            verticalVelocity = 0f;
            pitch = NormalizePitch(tilt);
            viewTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Called by menu or pause presentation before it takes focus.</summary>
        public void SetMenuOpen(bool value)
        {
            menuOpen = value;
            if (menuOpen && readsNativeInput) ReleasePointer();
            else if (readsNativeInput) CapturePointer();
        }

        /// <summary>
        /// Gives one modal presentation component ownership of Escape. The
        /// movement controller still supplies the pause and pointer behavior.
        /// </summary>
        public void SetModalInputOwner(bool value)
        {
            modalInputOwner = value;
        }

        private static float NormalizePitch(float angle)
        {
            return angle > 180f ? angle - 360f : angle;
        }

        private static void CapturePointer()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void ReleasePointer()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public readonly struct FirstPersonInputFrame
    {
        public FirstPersonInputFrame(Vector2 move, Vector2 look)
        {
            Move = move;
            Look = look;
        }

        public Vector2 Move { get; }
        public Vector2 Look { get; }
    }

    public interface IFirstPersonInput
    {
        FirstPersonInputFrame Read();
    }

    internal sealed class LegacyFirstPersonInput : IFirstPersonInput
    {
        /// <summary>How fast a controller turns the view at full tilt, in the units of <see cref="KeyboardLookBindings"/>.</summary>
        private static readonly Vector2 PadLook = new Vector2(85f, 55f);

        public FirstPersonInputFrame Read()
        {
            var keyboardLook = KeyboardLookBindings.Resolve(Input.GetKey(KeyCode.LeftArrow), Input.GetKey(KeyCode.RightArrow),
                Input.GetKey(KeyCode.UpArrow), Input.GetKey(KeyCode.DownArrow), Time.deltaTime);
            var keyboardMove = KeyboardMovementBindings.Resolve(Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.D),
                Input.GetKey(KeyCode.W), Input.GetKey(KeyCode.S));
            return new FirstPersonInputFrame(
                keyboardMove + Pad.Move,
                new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) + keyboardLook + Vector2.Scale(Pad.Look, PadLook) * Time.deltaTime);
        }
    }
}
