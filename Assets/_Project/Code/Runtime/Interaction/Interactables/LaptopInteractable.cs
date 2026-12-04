using System;
using FreelancerSim.Core;
using FreelancerSim.Player;
using FreelancerSim.Systems;
using UnityEngine;

namespace FreelancerSim.Interaction.Interactables
{
    /// <summary>
    /// Titik Interaksi 1 (Meja/Laptop) — membuka layar Laptop (CV, Lowongan Kerja, Interview, Project/Side Mission),
    /// otomatis mem-pause GameTimeManager dan mengunci gerak FPP sampai CloseLaptop() dipanggil.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class LaptopInteractable : InteractableBase
    {
        public static LaptopInteractable Instance { get; private set; }
        private const string TimePauseKey = "Laptop";

        [Header("Laptop Settings")]
        [Tooltip("Jika aktif, membuka Laptop akan mengunci kontrol FPP dan mem-pause waktu game sampai CloseLaptop() dipanggil.")]
        [SerializeField] private bool _lockPlayerAndPauseTime = true;

        [SerializeField] private string _placeholderFeedback = "Laptop dibuka — waktu game di-pause.";

        [Header("System References (Optional - Auto-detect)")]
        [SerializeField] private GameTimeManager _timeManager;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onLaptopOpenedChannel;
        [SerializeField] private VoidEventChannelSO _onLaptopClosedChannel;

        private FirstPersonController _lockedPlayer;
        private PlayerInteractor _lockedInteractor;

        public bool IsOpen { get; private set; }
        public override KosInteractableType InteractableType => KosInteractableType.Laptop;

        public event Action<LaptopInteractable> OnLaptopOpened;
        public event Action<LaptopInteractable> OnLaptopClosed;

        private void Reset()
        {
            _displayName = "Meja / Laptop";
            _promptAction = "Buka Laptop";
        }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            if (_timeManager == null)
            {
                _timeManager = GameTimeManager.Instance;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Configure(GameTimeManager timeManager)
        {
            _timeManager = timeManager;
        }

        private void OnDisable()
        {
            if (IsOpen)
            {
                CloseLaptop();
            }
        }

        public override bool CanInteract(InteractionContext context)
        {
            return base.CanInteract(context) && !IsOpen;
        }

        protected override void OnInteractExecuted(InteractionContext context)
        {
            if (_lockPlayerAndPauseTime)
            {
                IsOpen = true;
                _lockedPlayer = context.PlayerController;
                _lockedInteractor = context.Interactor;

                if (_lockedPlayer != null) _lockedPlayer.SetControlEnabled(false);
                if (_lockedInteractor != null) _lockedInteractor.SetInteractionEnabled(false);
                if (_timeManager != null) _timeManager.SetPauseSource(TimePauseKey, true);
            }

            Debug.Log("[LaptopInteractable] Laptop dibuka oleh player.", this);
            context.ShowFeedback(_placeholderFeedback);

            OnLaptopOpened?.Invoke(this);
            if (_onLaptopOpenedChannel != null)
            {
                _onLaptopOpenedChannel.RaiseEvent();
            }
        }

        /// <summary>
        /// Dipanggil oleh Laptop UI Controller saat player menutup layar Laptop.
        /// </summary>
        public void CloseLaptop()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;

            if (_timeManager != null)
            {
                _timeManager.SetPauseSource(TimePauseKey, false);
            }

            if (_lockedPlayer != null)
            {
                _lockedPlayer.SetControlEnabled(true);
                _lockedPlayer = null;
            }

            if (_lockedInteractor != null)
            {
                _lockedInteractor.SetInteractionEnabled(true);
                _lockedInteractor = null;
            }

            Debug.Log("[LaptopInteractable] Laptop ditutup — waktu game dilanjutkan.", this);

            OnLaptopClosed?.Invoke(this);
            if (_onLaptopClosedChannel != null)
            {
                _onLaptopClosedChannel.RaiseEvent();
            }
        }
    }
}
