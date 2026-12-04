using System;
using FreelancerSim.Player;
using UnityEngine;

namespace FreelancerSim.Interaction
{
    /// <summary>
    /// Mendeteksi objek IInteractable di depan kamera FPP (Raycast + mobile aim-assist SphereCast)
    /// dan mengeksekusi interaksi saat tombol Interact ditekan.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }
        [Header("Detection Settings")]
        [Tooltip("Kamera FPP yang menjadi asal raycast. Kosongkan untuk memakai Main Camera / child Camera.")]
        [SerializeField] private Camera _raycastCamera;

        [Tooltip("Jarak maksimum interaksi dari mata player (meter).")]
        [Min(0.5f)]
        [SerializeField] private float _interactDistance = 2.6f;

        [Tooltip("Radius kecil untuk membantu bidikan sentuh mobile (SphereCast fallback). 0 = raycast murni.")]
        [Range(0f, 0.25f)]
        [SerializeField] private float _mobileAimAssistRadius = 0.08f;

        [Tooltip("Layer yang bisa dideteksi interaksi (default: Everything kecuali Ignore Raycast).")]
        [SerializeField] private LayerMask _interactableMask = ~(1 << 2);

        [Header("References")]
        [SerializeField] private FirstPersonController _playerController;
        [SerializeField] private MonoBehaviour _inputSourceBehaviour;

        private IPlayerInputSource _inputSource;
        private IInteractable _currentTarget;
        private bool _lastCanInteract;
        private string _lastPromptText;
        private bool _isInteractionEnabled = true;

        /// <summary>
        /// Dipanggil setiap target fokus berubah atau status CanInteract-nya berubah.
        /// Parameter: (target, canInteract, promptOrDisabledReason).
        /// </summary>
        public event Action<IInteractable, bool, string> OnTargetChanged;

        /// <summary>Dipanggil setelah interaksi berhasil dieksekusi.</summary>
        public event Action<IInteractable> OnInteracted;

        /// <summary>Dipanggil saat objek mengirim pesan umpan balik untuk ditampilkan di HUD.</summary>
        public event Action<string> OnFeedbackMessage;

        public IInteractable CurrentTarget => _currentTarget;
        public bool IsInteractionEnabled => _isInteractionEnabled;

        private void Awake()
        {
            Instance = this;

            if (_raycastCamera == null)
            {
                _raycastCamera = GetComponentInChildren<Camera>();
                if (_raycastCamera == null)
                {
                    _raycastCamera = Camera.main;
                }
            }

            if (_playerController == null)
            {
                _playerController = GetComponent<FirstPersonController>();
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

        private void OnEnable()
        {
            if (_inputSource != null)
            {
                _inputSource.InteractPressed += HandleInteractPressed;
            }
        }

        private void OnDisable()
        {
            if (_inputSource != null)
            {
                _inputSource.InteractPressed -= HandleInteractPressed;
            }

            ClearCurrentTarget();
        }

        private void Update()
        {
            if (!_isInteractionEnabled)
            {
                ClearCurrentTarget();
                return;
            }

            DetectInteractable();
        }

        /// <summary>
        /// Aktifkan/nonaktifkan deteksi interaksi (misal saat UI modal Laptop sedang terbuka).
        /// </summary>
        public void SetInteractionEnabled(bool enabled)
        {
            _isInteractionEnabled = enabled;
            if (!enabled)
            {
                ClearCurrentTarget();
            }
        }

        /// <summary>
        /// Eksekusi interaksi dengan target yang sedang dilihat.
        /// Bisa dipanggil langsung dari tombol HUD Interact maupun event input.
        /// </summary>
        public void TryInteract()
        {
            if (!_isInteractionEnabled || _currentTarget == null)
            {
                return;
            }

            InteractionContext context = BuildContext();
            bool couldInteract = _currentTarget.CanInteract(context);

            _currentTarget.Interact(context);

            if (couldInteract)
            {
                OnInteracted?.Invoke(_currentTarget);
            }

            // Refresh status prompt setelah interaksi (misal pintu berubah status buka/tutup)
            RefreshCurrentTargetState();
        }

        /// <summary>
        /// Helper untuk wiring via kode atau Editor setup tool.
        /// </summary>
        public void Configure(Camera raycastCamera, FirstPersonController playerController, MonoBehaviour inputSourceBehaviour)
        {
            _raycastCamera = raycastCamera;
            _playerController = playerController;
            _inputSourceBehaviour = inputSourceBehaviour;
            ResolveInputSource();
        }

        private void HandleInteractPressed()
        {
            TryInteract();
        }

        private void ResolveInputSource()
        {
            if (_inputSource != null)
            {
                _inputSource.InteractPressed -= HandleInteractPressed;
            }

            if (_inputSourceBehaviour is IPlayerInputSource explicitSource)
            {
                _inputSource = explicitSource;
            }
            else
            {
                _inputSource = GetComponent<IPlayerInputSource>();
                if (_inputSource == null)
                {
                    _inputSource = MobileInputRouter.Instance;
                }
            }

            if (isActiveAndEnabled && _inputSource != null)
            {
                _inputSource.InteractPressed += HandleInteractPressed;
            }
        }

        private void DetectInteractable()
        {
            if (_raycastCamera == null)
            {
                ClearCurrentTarget();
                return;
            }

            Ray ray = new Ray(_raycastCamera.transform.position, _raycastCamera.transform.forward);
            IInteractable detected = null;

            if (Physics.Raycast(ray, out RaycastHit hit, _interactDistance, _interactableMask, QueryTriggerInteraction.Collide))
            {
                detected = hit.collider.GetComponentInParent<IInteractable>();
            }

            if (detected == null && _mobileAimAssistRadius > 0f)
            {
                if (Physics.SphereCast(ray, _mobileAimAssistRadius, out RaycastHit sphereHit, _interactDistance, _interactableMask, QueryTriggerInteraction.Collide))
                {
                    detected = sphereHit.collider.GetComponentInParent<IInteractable>();
                }
            }

            if (!ReferenceEquals(detected, _currentTarget))
            {
                _currentTarget?.OnFocusExit();
                _currentTarget = detected;
                _currentTarget?.OnFocusEnter();

                EmitTargetState(forceEmit: true);
            }
            else if (_currentTarget != null)
            {
                RefreshCurrentTargetState();
            }
        }

        private void RefreshCurrentTargetState()
        {
            if (_currentTarget == null)
            {
                return;
            }

            EmitTargetState(forceEmit: false);
        }

        private void EmitTargetState(bool forceEmit)
        {
            if (_currentTarget == null)
            {
                if (forceEmit || _lastPromptText != null)
                {
                    _lastCanInteract = false;
                    _lastPromptText = null;
                    OnTargetChanged?.Invoke(null, false, string.Empty);
                }

                return;
            }

            InteractionContext context = BuildContext();
            bool canInteract = _currentTarget.CanInteract(context);
            string prompt = canInteract
                ? _currentTarget.PromptAction
                : _currentTarget.GetDisabledReason(context);

            if (forceEmit || canInteract != _lastCanInteract || prompt != _lastPromptText)
            {
                _lastCanInteract = canInteract;
                _lastPromptText = prompt;
                OnTargetChanged?.Invoke(_currentTarget, canInteract, prompt);
            }
        }

        private void ClearCurrentTarget()
        {
            if (_currentTarget == null)
            {
                return;
            }

            _currentTarget.OnFocusExit();
            _currentTarget = null;
            _lastCanInteract = false;
            _lastPromptText = null;
            OnTargetChanged?.Invoke(null, false, string.Empty);
        }

        private InteractionContext BuildContext()
        {
            return new InteractionContext(gameObject, this, _playerController, RaiseFeedback);
        }

        private void RaiseFeedback(string message)
        {
            OnFeedbackMessage?.Invoke(message);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Transform origin = _raycastCamera != null ? _raycastCamera.transform : transform;
            Gizmos.color = _currentTarget != null ? Color.green : Color.cyan;
            Gizmos.DrawLine(origin.position, origin.position + origin.forward * _interactDistance);
        }
#endif
    }
}
