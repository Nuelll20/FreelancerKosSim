using System;
using FreelancerSim.Core;
using FreelancerSim.Player;
using FreelancerSim.Systems;
using UnityEngine;

namespace FreelancerSim.Interaction.Interactables
{
    /// <summary>
    /// Titik Interaksi 2 (HP HUD) — diakses lewat tombol HP di HUD (bukan collider 3D),
    /// tetap mengimplementasikan IInteractable untuk konsistensi arsitektur interaksi.
    /// Mem-pause GameTimeManager dan mengunci FPP saat HP dibuka (untuk YoFood, Pesan/Email Screening CV, Tagihan Kos).
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class PhoneHudInteractable : MonoBehaviour, IInteractable
    {
        public static PhoneHudInteractable Instance { get; private set; }
        private const string TimePauseKey = "Phone";

        [Header("Phone Info")]
        [SerializeField] private string _displayName = "HP";
        [SerializeField] private string _promptAction = "Buka HP";

        [Header("References (Optional - Auto-detect)")]
        [SerializeField] private GameTimeManager _timeManager;
        [SerializeField] private FirstPersonController _playerController;
        [SerializeField] private PlayerInteractor _playerInteractor;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onPhoneOpenedChannel;
        [SerializeField] private VoidEventChannelSO _onPhoneClosedChannel;

        public string DisplayName => _displayName;
        public string PromptAction => _promptAction;
        public KosInteractableType InteractableType => KosInteractableType.PhoneHud;
        public bool IsOpen { get; private set; }

        public event Action<PhoneHudInteractable> OnPhoneOpened;
        public event Action<PhoneHudInteractable> OnPhoneClosed;

        private void Awake()
        {
            Instance = this;
            if (_timeManager == null) _timeManager = GameTimeManager.Instance;
            if (_playerController == null) _playerController = FirstPersonController.Instance;
            if (_playerInteractor == null) _playerInteractor = PlayerInteractor.Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDisable()
        {
            if (IsOpen)
            {
                ClosePhone();
            }
        }

        public bool CanInteract(InteractionContext context)
        {
            return !IsOpen;
        }

        public string GetDisabledReason(InteractionContext context)
        {
            return "HP sedang terbuka.";
        }

        public void Interact(InteractionContext context)
        {
            OpenPhone();
        }

        public void OnFocusEnter() { }
        public void OnFocusExit() { }

        public void TogglePhone()
        {
            if (IsOpen)
            {
                ClosePhone();
            }
            else
            {
                OpenPhone();
            }
        }

        public void OpenPhone()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;

            if (_timeManager != null) _timeManager.SetPauseSource(TimePauseKey, true);
            if (_playerController != null) _playerController.SetControlEnabled(false);
            if (_playerInteractor != null) _playerInteractor.SetInteractionEnabled(false);

            Debug.Log("[PhoneHudInteractable] HP dibuka — waktu game di-pause.", this);

            OnPhoneOpened?.Invoke(this);
            if (_onPhoneOpenedChannel != null)
            {
                _onPhoneOpenedChannel.RaiseEvent();
            }
        }

        public void ClosePhone()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;

            if (_timeManager != null) _timeManager.SetPauseSource(TimePauseKey, false);
            if (_playerController != null) _playerController.SetControlEnabled(true);
            if (_playerInteractor != null) _playerInteractor.SetInteractionEnabled(true);

            Debug.Log("[PhoneHudInteractable] HP ditutup — waktu game dilanjutkan.", this);

            OnPhoneClosed?.Invoke(this);
            if (_onPhoneClosedChannel != null)
            {
                _onPhoneClosedChannel.RaiseEvent();
            }
        }

        public void Configure(
            GameTimeManager timeManager,
            FirstPersonController playerController,
            PlayerInteractor playerInteractor)
        {
            _timeManager = timeManager;
            _playerController = playerController;
            _playerInteractor = playerInteractor;
        }
    }
}
