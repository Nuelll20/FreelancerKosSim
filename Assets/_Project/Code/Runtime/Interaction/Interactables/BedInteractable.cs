using System;
using FreelancerSim.Core;
using FreelancerSim.Systems;
using UnityEngine;

namespace FreelancerSim.Interaction.Interactables
{
    /// <summary>
    /// Titik Interaksi 4 (Kasur) — tidur untuk memulihkan Energy & Mood,
    /// memicu pergantian hari (07:00) dan pengecekan siklus tagihan kos 14 hari.
    /// </summary>
    public class BedInteractable : InteractableBase
    {
        [Header("Sleep Settings")]
        [Tooltip("True di Fase 1 agar interaksi Kasur langsung memulihkan stats dan ganti hari. Set False di Fase 2 jika memakai popup konfirmasi.")]
        [SerializeField] private bool _autoAdvanceDayOnInteract = true;

        [Header("System References (Optional - Auto-detect)")]
        [SerializeField] private GameTimeManager _timeManager;
        [SerializeField] private PlayerStatsManager _statsManager;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onSleepRequestedChannel;

        public override KosInteractableType InteractableType => KosInteractableType.Bed;

        public event Action<BedInteractable> OnSleepRequested;

        private void Reset()
        {
            _displayName = "Kasur";
            _promptAction = "Tidur (Ganti Hari)";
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

        protected override void OnInteractExecuted(InteractionContext context)
        {
            Debug.Log("[BedInteractable] Player memilih tidur di kasur.", this);

            OnSleepRequested?.Invoke(this);
            if (_onSleepRequestedChannel != null)
            {
                _onSleepRequestedChannel.RaiseEvent();
            }

            if (_autoAdvanceDayOnInteract)
            {
                if (_statsManager != null)
                {
                    _statsManager.ApplySleepRecovery();
                }

                if (_timeManager != null)
                {
                    _timeManager.AdvanceToNextDay();
                    context.ShowFeedback($"Selamat pagi! Hari ke-{_timeManager.CurrentDay} (07:00). Energy & Mood pulih.");
                }
                else
                {
                    context.ShowFeedback("Tidur nyenyak! Energy & Mood pulih.");
                }
            }
        }
    }
}
