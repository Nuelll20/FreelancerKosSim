using System;
using FreelancerSim.Core;
using FreelancerSim.Systems;
using UnityEngine;

namespace FreelancerSim.Interaction.Interactables
{
    /// <summary>
    /// Titik Interaksi ke-5 (Properti Tambahan Kamar Kos, misal: Sudut Santai / Galon Air / Cermin / Kipas).
    /// Fleksibel dikonfigurasi di Inspector untuk menambah sedikit Energy/Mood harian.
    /// </summary>
    public class RoomPropInteractable : InteractableBase
    {
        [Header("Room Prop Effects")]
        [SerializeField] private float _energyDelta = 8f;
        [SerializeField] private float _moodDelta = 12f;

        [Tooltip("Waktu game (menit) yang dihabiskan saat memakai properti ini.")]
        [Min(0f)]
        [SerializeField] private float _timeCostGameMinutes = 15f;

        [Tooltip("Batas pemakaian per hari game (0 = tak terbatas).")]
        [Min(0)]
        [SerializeField] private int _maxUsesPerDay = 1;

        [SerializeField] private string _usedUpReason = "Sudah dipakai hari ini. Coba lagi besok!";
        [SerializeField] private string _successMessage = "Minum air & tarik napas sebentar... Pikiran jadi lebih segar!";

        [Header("System References (Optional - Auto-detect)")]
        [SerializeField] private GameTimeManager _timeManager;
        [SerializeField] private PlayerStatsManager _statsManager;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onPropUsedChannel;

        private int _usesToday;

        public override KosInteractableType InteractableType => KosInteractableType.RoomProp;
        public int UsesToday => _usesToday;

        public event Action<RoomPropInteractable> OnPropUsed;

        private void Reset()
        {
            _displayName = "Sudut Santai (Galon & Cermin)";
            _promptAction = "Istirahat Sebentar";
        }

        protected override void Awake()
        {
            base.Awake();
            if (_timeManager == null) _timeManager = GameTimeManager.Instance;
            if (_statsManager == null) _statsManager = PlayerStatsManager.Instance;
        }

        public void Configure(GameTimeManager timeManager, PlayerStatsManager statsManager)
        {
            _timeManager = timeManager;
            _statsManager = statsManager;
        }

        private void OnEnable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnDayStarted += HandleDayStarted;
            }
        }

        private void OnDisable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnDayStarted -= HandleDayStarted;
            }
        }

        public override bool CanInteract(InteractionContext context)
        {
            if (!base.CanInteract(context))
            {
                return false;
            }

            if (_maxUsesPerDay > 0 && _usesToday >= _maxUsesPerDay)
            {
                return false;
            }

            return true;
        }

        public override string GetDisabledReason(InteractionContext context)
        {
            if (_maxUsesPerDay > 0 && _usesToday >= _maxUsesPerDay)
            {
                return _usedUpReason;
            }

            return base.GetDisabledReason(context);
        }

        protected override void OnInteractExecuted(InteractionContext context)
        {
            _usesToday++;

            if (_statsManager != null)
            {
                _statsManager.ModifyEnergy(_energyDelta);
                _statsManager.ModifyMood(_moodDelta);
            }

            if (_timeManager != null && _timeCostGameMinutes > 0f)
            {
                _timeManager.AdvanceTimeMinutes(_timeCostGameMinutes);
            }

            string statInfo = BuildStatSummary();
            string feedback = string.IsNullOrEmpty(statInfo)
                ? _successMessage
                : $"{_successMessage} ({statInfo})";

            context.ShowFeedback(feedback);
            Debug.Log($"[RoomPropInteractable] {_displayName} digunakan ({_usesToday}/{_maxUsesPerDay}).", this);

            OnPropUsed?.Invoke(this);
            if (_onPropUsedChannel != null)
            {
                _onPropUsedChannel.RaiseEvent();
            }
        }

        private void HandleDayStarted(int newDay)
        {
            _usesToday = 0;
        }

        private string BuildStatSummary()
        {
            if (Mathf.Approximately(_energyDelta, 0f) && Mathf.Approximately(_moodDelta, 0f))
            {
                return string.Empty;
            }

            string energyPart = !Mathf.Approximately(_energyDelta, 0f)
                ? $"Energy {(_energyDelta > 0f ? "+" : "")}{Mathf.RoundToInt(_energyDelta)}"
                : string.Empty;

            string moodPart = !Mathf.Approximately(_moodDelta, 0f)
                ? $"Mood {(_moodDelta > 0f ? "+" : "")}{Mathf.RoundToInt(_moodDelta)}"
                : string.Empty;

            if (!string.IsNullOrEmpty(energyPart) && !string.IsNullOrEmpty(moodPart))
            {
                return $"{energyPart}, {moodPart}";
            }

            return !string.IsNullOrEmpty(energyPart) ? energyPart : moodPart;
        }
    }
}
