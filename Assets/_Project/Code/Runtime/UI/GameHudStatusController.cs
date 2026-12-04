using FreelancerSim.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FreelancerSim.UI
{
    /// <summary>
    /// Menampilkan status utama HUD secara reaktif dari event GameTimeManager & PlayerStatsManager:
    /// Hari & Jam (termasuk indikator PAUSED), Energy bar, Mood bar, Uang, dan countdown Tagihan Kos 14 hari.
    /// Mendukung TMP_Text (UI final Peran 3) maupun UnityEngine.UI.Text (greybox Fase 1).
    /// </summary>
    public class GameHudStatusController : MonoBehaviour
    {
        [Header("System References (Optional - Auto-detect)")]
        [SerializeField] private GameTimeManager _timeManager;
        [SerializeField] private PlayerStatsManager _statsManager;
        [SerializeField] private YoFoodDeliveryService _yoFoodService;
        [SerializeField] private InteractionHUDController _interactionHud;

        [Header("Day & Clock Display")]
        [SerializeField] private TMP_Text _dayTimeTmpText;
        [SerializeField] private Text _dayTimeLegacyText;

        [Header("Rent Cycle Display")]
        [SerializeField] private TMP_Text _rentTmpText;
        [SerializeField] private Text _rentLegacyText;

        [Header("Money Display")]
        [SerializeField] private TMP_Text _moneyTmpText;
        [SerializeField] private Text _moneyLegacyText;

        [Header("Energy & Mood Bars")]
        [SerializeField] private Slider _energySlider;
        [SerializeField] private TMP_Text _energyTmpText;
        [SerializeField] private Text _energyLegacyText;

        [SerializeField] private Slider _moodSlider;
        [SerializeField] private TMP_Text _moodTmpText;
        [SerializeField] private Text _moodLegacyText;

        private void Awake()
        {
            if (_timeManager == null) _timeManager = GameTimeManager.Instance;
            if (_statsManager == null) _statsManager = PlayerStatsManager.Instance;
            if (_yoFoodService == null) _yoFoodService = YoFoodDeliveryService.Instance;
            if (_interactionHud == null) _interactionHud = GetComponent<InteractionHUDController>();
        }

        private void OnEnable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnTimeChanged += HandleTimeChanged;
                _timeManager.OnDayStarted += HandleDayStarted;
                _timeManager.OnPauseStateChanged += HandlePauseStateChanged;
                _timeManager.OnMidnightReached += HandleMidnightReached;
            }

            if (_statsManager != null)
            {
                _statsManager.OnEnergyChanged += HandleEnergyChanged;
                _statsManager.OnMoodChanged += HandleMoodChanged;
                _statsManager.OnMoneyChanged += HandleMoneyChanged;
                _statsManager.OnRentStatusChanged += HandleRentStatusChanged;
                _statsManager.OnRentDueTriggered += HandleRentDueTriggered;
            }

            if (_yoFoodService != null)
            {
                _yoFoodService.OnDeliveryNotification += HandleExternalNotification;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnTimeChanged -= HandleTimeChanged;
                _timeManager.OnDayStarted -= HandleDayStarted;
                _timeManager.OnPauseStateChanged -= HandlePauseStateChanged;
                _timeManager.OnMidnightReached -= HandleMidnightReached;
            }

            if (_statsManager != null)
            {
                _statsManager.OnEnergyChanged -= HandleEnergyChanged;
                _statsManager.OnMoodChanged -= HandleMoodChanged;
                _statsManager.OnMoneyChanged -= HandleMoneyChanged;
                _statsManager.OnRentStatusChanged -= HandleRentStatusChanged;
                _statsManager.OnRentDueTriggered -= HandleRentDueTriggered;
            }

            if (_yoFoodService != null)
            {
                _yoFoodService.OnDeliveryNotification -= HandleExternalNotification;
            }
        }

        public void ConfigureLegacyGreybox(
            GameTimeManager timeManager,
            PlayerStatsManager statsManager,
            YoFoodDeliveryService yoFoodService,
            InteractionHUDController interactionHud,
            Text dayTimeText,
            Text rentText,
            Text moneyText,
            Slider energySlider,
            Text energyText,
            Slider moodSlider,
            Text moodText)
        {
            _timeManager = timeManager;
            _statsManager = statsManager;
            _yoFoodService = yoFoodService;
            _interactionHud = interactionHud;
            _dayTimeLegacyText = dayTimeText;
            _rentLegacyText = rentText;
            _moneyLegacyText = moneyText;
            _energySlider = energySlider;
            _energyLegacyText = energyText;
            _moodSlider = moodSlider;
            _moodLegacyText = moodText;
        }

        public void RefreshAll()
        {
            UpdateDayTimeLabel();

            if (_statsManager != null)
            {
                HandleEnergyChanged(_statsManager.Energy, _statsManager.MaxEnergy);
                HandleMoodChanged(_statsManager.Mood, _statsManager.MaxMood);
                HandleMoneyChanged(_statsManager.Money, 0);
                long displayRent = _statsManager.IsRentDue
                    ? _statsManager.UnpaidRentBalance
                    : _statsManager.RentAmountPerCycle;
                HandleRentStatusChanged(_statsManager.DaysUntilNextRent, displayRent, _statsManager.IsRentDue);
            }
        }

        private void HandleTimeChanged(int hour, int minute)
        {
            UpdateDayTimeLabel();
        }

        private void HandleDayStarted(int day)
        {
            UpdateDayTimeLabel();
        }

        private void HandlePauseStateChanged(bool isPaused)
        {
            UpdateDayTimeLabel();
        }

        private void HandleMidnightReached()
        {
            HandleExternalNotification("Sudah jam 24:00! Segera tidur di Kasur untuk memulai hari berikutnya.");
        }

        private void HandleRentDueTriggered(long totalDue)
        {
            HandleExternalNotification($"Tagihan Kos jatuh tempo: {PlayerStatsManager.FormatRupiah(totalDue)}! Bayar lewat HP.");
        }

        private void HandleExternalNotification(string message)
        {
            if (_interactionHud != null)
            {
                _interactionHud.ShowFeedback(message);
            }
        }

        private void HandleEnergyChanged(float current, float max)
        {
            if (_energySlider != null)
            {
                _energySlider.maxValue = max;
                _energySlider.value = current;
            }

            SetText(_energyTmpText, _energyLegacyText, $"Energy: {Mathf.RoundToInt(current)}/{Mathf.RoundToInt(max)}");
        }

        private void HandleMoodChanged(float current, float max)
        {
            if (_moodSlider != null)
            {
                _moodSlider.maxValue = max;
                _moodSlider.value = current;
            }

            SetText(_moodTmpText, _moodLegacyText, $"Mood: {Mathf.RoundToInt(current)}/{Mathf.RoundToInt(max)}");
        }

        private void HandleMoneyChanged(long current, long delta)
        {
            SetText(_moneyTmpText, _moneyLegacyText, PlayerStatsManager.FormatRupiah(current));
        }

        private void HandleRentStatusChanged(int daysRemaining, long amount, bool isRentDue)
        {
            string rentLabel = isRentDue
                ? $"TAGIHAN KOS JATUH TEMPO: {PlayerStatsManager.FormatRupiah(amount)}"
                : $"Tagihan Kos: H-{daysRemaining} ({PlayerStatsManager.FormatRupiah(amount)})";

            SetText(_rentTmpText, _rentLegacyText, rentLabel);
        }

        private void UpdateDayTimeLabel()
        {
            if (_timeManager == null)
            {
                return;
            }

            string pauseTag = _timeManager.IsPaused ? " [PAUSED]" : string.Empty;
            string label = $"Hari {_timeManager.CurrentDay}  |  {_timeManager.GetFormattedTime()}{pauseTag}";
            SetText(_dayTimeTmpText, _dayTimeLegacyText, label);
        }

        private static void SetText(TMP_Text tmpText, Text legacyText, string value)
        {
            if (tmpText != null) tmpText.text = value;
            if (legacyText != null) legacyText.text = value;
        }
    }
}
