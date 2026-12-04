using FreelancerSim.Data;
using UnityEngine;

namespace FreelancerSim.Player
{
    /// <summary>
    /// Controller First-Person (FPP) mobile-first berbasis CharacterController.
    /// Terpisah dari UI lewat IPlayerInputSource dan konfigurasi PlayerMovementConfigSO.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public static FirstPersonController Instance { get; private set; }
        [Header("References")]
        [Tooltip("Transform kamera FPP (biasanya Main Camera sebagai child di tinggi mata ~1.6m).")]
        [SerializeField] private Transform _cameraPivot;

        [Tooltip("Komponen yang mengimplementasikan IPlayerInputSource (misal MobileInputRouter). Kosongkan untuk auto-detect.")]
        [SerializeField] private MonoBehaviour _inputSourceBehaviour;

        [Header("Configuration")]
        [Tooltip("ScriptableObject pengaturan kecepatan & sensitivitas kamera. Jika kosong, memakai nilai default aman.")]
        [SerializeField] private PlayerMovementConfigSO _config;

        private CharacterController _characterController;
        private IPlayerInputSource _inputSource;

        private Vector3 _currentHorizontalVelocity;
        private float _verticalVelocity;
        private float _cameraPitch;
        private float _defaultCameraLocalY;
        private float _headBobTimer;
        private bool _isControlEnabled = true;

        public bool IsControlEnabled => _isControlEnabled;
        public Transform CameraPivot => _cameraPivot;

        private float MoveSpeed => _config != null ? _config.MoveSpeed : 3.0f;
        private float SmoothSpeed => _config != null ? _config.MovementSmoothSpeed : 14f;
        private float Gravity => _config != null ? _config.Gravity : -19.62f;
        private float TouchSensitivity => _config != null ? _config.TouchLookSensitivity : 0.22f;
        private float EditorMouseSensitivity => _config != null ? _config.EditorMouseSensitivity : 0.18f;
        private float MinPitch => _config != null ? _config.MinPitch : -70f;
        private float MaxPitch => _config != null ? _config.MaxPitch : 75f;
        private bool EnableHeadBob => _config == null || _config.EnableHeadBob;
        private float HeadBobFrequency => _config != null ? _config.HeadBobFrequency : 8.5f;
        private float HeadBobAmplitude => _config != null ? _config.HeadBobAmplitude : 0.025f;

        private void Awake()
        {
            Instance = this;
            _characterController = GetComponent<CharacterController>();

            if (_cameraPivot == null)
            {
                Camera childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    _cameraPivot = childCamera.transform;
                }
            }

            if (_cameraPivot != null)
            {
                _defaultCameraLocalY = _cameraPivot.localPosition.y;
                float initialX = _cameraPivot.localEulerAngles.x;
                _cameraPitch = initialX > 180f ? initialX - 360f : initialX;
            }

            ResolveInputSource();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!_isControlEnabled)
            {
                ApplyGravityOnly(Time.deltaTime);
                return;
            }

            float dt = Time.deltaTime;
            HandleCameraLook();
            HandleMovement(dt);
            HandleHeadBob(dt);
        }

        /// <summary>
        /// Aktifkan/nonaktifkan kontrol FPP (misal saat membuka layar Laptop, YoFood, atau Dialog Interview).
        /// </summary>
        public void SetControlEnabled(bool enabled)
        {
            _isControlEnabled = enabled;
            _currentHorizontalVelocity = Vector3.zero;
            _inputSource?.ClearBufferedInputs();
        }

        /// <summary>
        /// Helper untuk wiring via kode atau Editor setup tool.
        /// </summary>
        public void Configure(Transform cameraPivot, MonoBehaviour inputSourceBehaviour, PlayerMovementConfigSO config = null)
        {
            _cameraPivot = cameraPivot;
            _inputSourceBehaviour = inputSourceBehaviour;
            if (config != null)
            {
                _config = config;
            }

            ResolveInputSource();
        }

        private void ResolveInputSource()
        {
            if (_inputSourceBehaviour is IPlayerInputSource explicitSource)
            {
                _inputSource = explicitSource;
                return;
            }

            _inputSource = GetComponent<IPlayerInputSource>();
            if (_inputSource != null)
            {
                return;
            }

            _inputSource = MobileInputRouter.Instance;
            if (_inputSource == null)
            {
                Debug.LogWarning("[FirstPersonController] Tidak menemukan IPlayerInputSource (MobileInputRouter) di scene.", this);
            }
        }

        private void HandleCameraLook()
        {
            if (_inputSource == null || _cameraPivot == null)
            {
                return;
            }

            Vector2 touchDelta = _inputSource.ConsumeTouchLookDelta() * TouchSensitivity;
            Vector2 mouseDelta = _inputSource.ConsumeEditorMouseLookDelta() * EditorMouseSensitivity;
            Vector2 totalLook = touchDelta + mouseDelta;

            if (totalLook.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            // Yaw pada body player
            transform.Rotate(Vector3.up, totalLook.x, Space.Self);

            // Pitch pada pivot kamera (terkunci agar tidak terbalik)
            _cameraPitch = Mathf.Clamp(_cameraPitch - totalLook.y, MinPitch, MaxPitch);
            _cameraPivot.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        private void HandleMovement(float dt)
        {
            Vector2 moveInput = _inputSource != null ? _inputSource.MoveInput : Vector2.zero;

            Vector3 desiredDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            if (desiredDirection.sqrMagnitude > 1f)
            {
                desiredDirection.Normalize();
            }

            Vector3 targetVelocity = desiredDirection * MoveSpeed;
            _currentHorizontalVelocity = Vector3.Lerp(
                _currentHorizontalVelocity,
                targetVelocity,
                1f - Mathf.Exp(-SmoothSpeed * dt));

            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += Gravity * dt;

            Vector3 finalVelocity = _currentHorizontalVelocity;
            finalVelocity.y = _verticalVelocity;

            _characterController.Move(finalVelocity * dt);
        }

        private void ApplyGravityOnly(float dt)
        {
            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += Gravity * dt;
            _characterController.Move(new Vector3(0f, _verticalVelocity * dt, 0f));
        }

        private void HandleHeadBob(float dt)
        {
            if (!EnableHeadBob || _cameraPivot == null)
            {
                return;
            }

            Vector3 localPos = _cameraPivot.localPosition;
            float speedRatio = Mathf.Clamp01(_currentHorizontalVelocity.magnitude / Mathf.Max(0.1f, MoveSpeed));

            if (_characterController.isGrounded && speedRatio > 0.1f)
            {
                _headBobTimer += dt * HeadBobFrequency * (0.6f + 0.4f * speedRatio);
                float bobOffset = Mathf.Sin(_headBobTimer) * HeadBobAmplitude * speedRatio;
                localPos.y = _defaultCameraLocalY + bobOffset;
            }
            else
            {
                _headBobTimer = 0f;
                localPos.y = Mathf.Lerp(localPos.y, _defaultCameraLocalY, 1f - Mathf.Exp(-10f * dt));
            }

            _cameraPivot.localPosition = localPos;
        }
    }
}
