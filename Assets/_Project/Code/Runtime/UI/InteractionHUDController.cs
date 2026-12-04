using FreelancerSim.Interaction;
using FreelancerSim.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FreelancerSim.UI
{
    /// <summary>
    /// Mengendalikan HUD interaksi mobile: crosshair tengah, tombol Interact dinamis,
    /// label prompt, dan toast pesan umpan balik.
    /// Mendukung TMP_Text (untuk UI final dari Peran 3) maupun legacy UnityEngine.UI.Text (untuk greybox cepat).
    /// </summary>
    public class InteractionHUDController : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private MobileInputRouter _inputRouter;

        [Header("Interact Button & Prompt")]
        [SerializeField] private Button _interactButton;
        [SerializeField] private GameObject _interactPromptRoot;

        [Tooltip("TextMeshPro untuk label tombol/prompt (direkomendasikan untuk UI final).")]
        [SerializeField] private TMP_Text _promptTmpText;

        [Tooltip("Fallback uGUI Text untuk greybox jika TMP Essentials belum di-import.")]
        [SerializeField] private Text _promptLegacyText;

        [Header("Crosshair")]
        [SerializeField] private Image _crosshairImage;
        [SerializeField] private Color _defaultCrosshairColor = new Color(1f, 1f, 1f, 0.65f);
        [SerializeField] private Color _focusedCrosshairColor = new Color(1f, 0.85f, 0.25f, 1f);
        [SerializeField] private float _defaultCrosshairScale = 1f;
        [SerializeField] private float _focusedCrosshairScale = 1.45f;

        [Header("Feedback Toast")]
        [SerializeField] private GameObject _feedbackRoot;
        [SerializeField] private TMP_Text _feedbackTmpText;
        [SerializeField] private Text _feedbackLegacyText;
        [Min(0.5f)]
        [SerializeField] private float _feedbackDuration = 2.6f;

        private float _feedbackTimer;

        private void Awake()
        {
            if (_interactor == null)
            {
                _interactor = PlayerInteractor.Instance;
            }

            if (_inputRouter == null)
            {
                _inputRouter = MobileInputRouter.Instance;
            }

            if (_interactPromptRoot == null && _interactButton != null)
            {
                _interactPromptRoot = _interactButton.gameObject;
            }
        }

        private void OnEnable()
        {
            if (_interactor != null)
            {
                _interactor.OnTargetChanged += HandleTargetChanged;
                _interactor.OnFeedbackMessage += ShowFeedback;
            }

            if (_interactButton != null)
            {
                _interactButton.onClick.AddListener(HandleInteractButtonClicked);
            }

            HideInteractPrompt();
            HideFeedback();
        }

        private void OnDisable()
        {
            if (_interactor != null)
            {
                _interactor.OnTargetChanged -= HandleTargetChanged;
                _interactor.OnFeedbackMessage -= ShowFeedback;
            }

            if (_interactButton != null)
            {
                _interactButton.onClick.RemoveListener(HandleInteractButtonClicked);
            }
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f)
                {
                    HideFeedback();
                }
            }
        }

        /// <summary>
        /// Helper wiring untuk Editor greybox builder atau prefab instantiation.
        /// </summary>
        public void Configure(
            PlayerInteractor interactor,
            MobileInputRouter inputRouter,
            Button interactButton,
            GameObject interactPromptRoot,
            Text promptLegacyText,
            Image crosshairImage,
            GameObject feedbackRoot,
            Text feedbackLegacyText)
        {
            _interactor = interactor;
            _inputRouter = inputRouter;
            _interactButton = interactButton;
            _interactPromptRoot = interactPromptRoot;
            _promptLegacyText = promptLegacyText;
            _crosshairImage = crosshairImage;
            _feedbackRoot = feedbackRoot;
            _feedbackLegacyText = feedbackLegacyText;
        }

        public void ShowFeedback(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            SetText(_feedbackTmpText, _feedbackLegacyText, message);

            if (_feedbackRoot != null)
            {
                _feedbackRoot.SetActive(true);
            }

            _feedbackTimer = _feedbackDuration;
        }

        private void HandleInteractButtonClicked()
        {
            if (_inputRouter != null)
            {
                _inputRouter.TriggerInteract();
                return;
            }

            if (_interactor != null)
            {
                _interactor.TryInteract();
            }
        }

        private void HandleTargetChanged(IInteractable target, bool canInteract, string promptText)
        {
            if (target == null)
            {
                HideInteractPrompt();
                return;
            }

            if (_interactPromptRoot != null)
            {
                _interactPromptRoot.SetActive(true);
            }

            if (_interactButton != null)
            {
                _interactButton.interactable = true;
            }

            string formatted = string.IsNullOrEmpty(promptText)
                ? target.DisplayName
                : $"{target.DisplayName}\n{promptText}";

            SetText(_promptTmpText, _promptLegacyText, formatted);
            SetCrosshairFocused(canInteract);
        }

        private void HideInteractPrompt()
        {
            if (_interactPromptRoot != null)
            {
                _interactPromptRoot.SetActive(false);
            }

            SetCrosshairFocused(false);
        }

        private void HideFeedback()
        {
            if (_feedbackRoot != null)
            {
                _feedbackRoot.SetActive(false);
            }
        }

        private void SetCrosshairFocused(bool focused)
        {
            if (_crosshairImage == null)
            {
                return;
            }

            _crosshairImage.color = focused ? _focusedCrosshairColor : _defaultCrosshairColor;
            float scale = focused ? _focusedCrosshairScale : _defaultCrosshairScale;
            _crosshairImage.rectTransform.localScale = Vector3.one * scale;
        }

        private static void SetText(TMP_Text tmpText, Text legacyText, string value)
        {
            if (tmpText != null)
            {
                tmpText.text = value;
            }

            if (legacyText != null)
            {
                legacyText.text = value;
            }
        }
    }
}
