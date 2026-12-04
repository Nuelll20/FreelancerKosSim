using System;
using FreelancerSim.Core;
using FreelancerSim.Data;
using UnityEngine;

namespace FreelancerSim.Systems
{
    /// <summary>
    /// Mengelola 2 bar utama (Energy & Mood), Uang player, drain pasif berdasarkan waktu game,
    /// pemulihan tidur, serta siklus tagihan kos tiap 14 hari game.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class PlayerStatsManager : MonoBehaviour
    {
        public static PlayerStatsManager Instance { get; private set; }
        [Header("References")]
        [SerializeField] private GameBalanceConfigSO _config;
        [SerializeField] private GameTimeManager _timeManager;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onRentDueChannel;
        [SerializeField] private VoidEventChannelSO _onRentPaidChannel;

        private float _energy;
        private float _mood;
        private long _money;
        private int _nextRentDueDay;
        private long _unpaidRentBalance;

        public float Energy => _energy;
        public float MaxEnergy => _config != null ? _config.MaxEnergy : 100f;
        public float EnergyNormalized => MaxEnergy > 0f ? _energy / MaxEnergy : 0f;

        public float Mood => _mood;
        public float MaxMood => _config != null ? _config.MaxMood : 100f;
        public float MoodNormalized => MaxMood > 0f ? _mood / MaxMood : 0f;

        public long Money => _money;
        public int RentCycleDays => _config != null ? Mathf.Max(1, _config.RentCycleDays) : 14;
        public long RentAmountPerCycle => _config != null ? _config.RentAmount : 750000;
        public int NextRentDueDay => _nextRentDueDay;
        public long UnpaidRentBalance => _unpaidRentBalance;
        public bool IsRentDue => _unpaidRentBalance > 0;

        public int DaysUntilNextRent
        {
            get
            {
                int currentDay = _timeManager != null ? _timeManager.CurrentDay : 1;
                return Mathf.Max(0, _nextRentDueDay - currentDay);
            }
        }

        /// <summary>(currentEnergy, maxEnergy)</summary>
        public event Action<float, float> OnEnergyChanged;

        /// <summary>(currentMood, maxMood)</summary>
        public event Action<float, float> OnMoodChanged;

        /// <summary>(currentMoney, deltaMoney)</summary>
        public event Action<long, long> OnMoneyChanged;

        /// <summary>(daysRemaining, unpaidOrUpcomingAmount, isRentDue)</summary>
        public event Action<int, long, bool> OnRentStatusChanged;

        /// <summary>Dipanggil ketika jatuh tempo tagihan kos 14 hari tiba. Parameter: total tagihan.</summary>
        public event Action<long> OnRentDueTriggered;

        /// <summary>Dipanggil setelah tagihan kos berhasil dibayar. Parameter: jumlah dibayar.</summary>
        public event Action<long> OnRentPaid;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[PlayerStatsManager] Ditemukan lebih dari satu instance di scene.", this);
            }

            Instance = this;

            if (_timeManager == null)
            {
                _timeManager = GameTimeManager.Instance;
            }

            InitializeDefaults();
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
            if (_timeManager != null)
            {
                _timeManager.OnGameMinutesProgressed += HandleGameMinutesProgressed;
                _timeManager.OnDayStarted += HandleDayStarted;
            }
        }

        private void OnDisable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnGameMinutesProgressed -= HandleGameMinutesProgressed;
                _timeManager.OnDayStarted -= HandleDayStarted;
            }
        }

        private void Start()
        {
            BroadcastAllStats();
        }

        public void ModifyEnergy(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float next = Mathf.Clamp(_energy + delta, 0f, MaxEnergy);
            if (!Mathf.Approximately(next, _energy))
            {
                _energy = next;
                OnEnergyChanged?.Invoke(_energy, MaxEnergy);
            }
        }

        public void ModifyMood(float delta)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float next = Mathf.Clamp(_mood + delta, 0f, MaxMood);
            if (!Mathf.Approximately(next, _mood))
            {
                _mood = next;
                OnMoodChanged?.Invoke(_mood, MaxMood);
            }
        }

        public void AddMoney(long amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _money += amount;
            OnMoneyChanged?.Invoke(_money, amount);
        }

        public bool TrySpendMoney(long amount)
        {
            if (amount < 0)
            {
                return false;
            }

            if (_money < amount)
            {
                return false;
            }

            _money -= amount;
            OnMoneyChanged?.Invoke(_money, -amount);
            return true;
        }

        public void ApplySleepRecovery()
        {
            float energyGain = _config != null ? _config.SleepEnergyRestore : 85f;
            float moodGain = _config != null ? _config.SleepMoodRestore : 20f;

            ModifyEnergy(energyGain);
            ModifyMood(moodGain);
        }

        /// <summary>
        /// Membayar tagihan kos yang sedang jatuh tempo (atau melunasi lebih awal jika diinginkan).
        /// </summary>
        public bool TryPayRent()
        {
            if (_unpaidRentBalance <= 0)
            {
                return false;
            }

            long amountToPay = _unpaidRentBalance;
            if (!TrySpendMoney(amountToPay))
            {
                return false;
            }

            _unpaidRentBalance = 0;
            BroadcastRentStatus();

            OnRentPaid?.Invoke(amountToPay);
            if (_onRentPaidChannel != null)
            {
                _onRentPaidChannel.RaiseEvent();
            }

            Debug.Log($"[PlayerStatsManager] Tagihan kos Rp {amountToPay:N0} berhasil dibayar!", this);
            return true;
        }

        /// <summary>
        /// Untuk sistem Save/Load di Sprint selanjutnya.
        /// </summary>
        public void RestoreState(float energy, float mood, long money, int nextRentDueDay, long unpaidRentBalance)
        {
            _energy = Mathf.Clamp(energy, 0f, MaxEnergy);
            _mood = Mathf.Clamp(mood, 0f, MaxMood);
            _money = Math.Max(0, money);
            _nextRentDueDay = Mathf.Max(1, nextRentDueDay);
            _unpaidRentBalance = Math.Max(0, unpaidRentBalance);
            BroadcastAllStats();
        }

        public void Configure(GameBalanceConfigSO config, GameTimeManager timeManager)
        {
            _config = config;
            _timeManager = timeManager;
            InitializeDefaults();
        }

        public static string FormatRupiah(long amount)
        {
            return "Rp " + amount.ToString("N0").Replace(',', '.');
        }

        private void InitializeDefaults()
        {
            _energy = _config != null ? Mathf.Clamp(_config.StartingEnergy, 0f, MaxEnergy) : 100f;
            _mood = _config != null ? Mathf.Clamp(_config.StartingMood, 0f, MaxMood) : 85f;
            _money = _config != null ? _config.StartingMoney : 500000;
            _nextRentDueDay = 1 + RentCycleDays;
            _unpaidRentBalance = 0;
        }

        private void HandleGameMinutesProgressed(float deltaGameMinutes)
        {
            float deltaGameHours = deltaGameMinutes / 60f;
            float energyDrain = (_config != null ? _config.PassiveEnergyDrainPerGameHour : 1.5f) * deltaGameHours;
            float moodDrain = (_config != null ? _config.PassiveMoodDrainPerGameHour : 1.0f) * deltaGameHours;

            if (energyDrain > 0f) ModifyEnergy(-energyDrain);
            if (moodDrain > 0f) ModifyMood(-moodDrain);
        }

        private void HandleDayStarted(int newDay)
        {
            if (newDay >= _nextRentDueDay)
            {
                _unpaidRentBalance += RentAmountPerCycle;
                _nextRentDueDay += RentCycleDays;

                OnRentDueTriggered?.Invoke(_unpaidRentBalance);
                if (_onRentDueChannel != null)
                {
                    _onRentDueChannel.RaiseEvent();
                }

                Debug.Log($"[PlayerStatsManager] Jatuh tempo tagihan kos! Total tagihan: {FormatRupiah(_unpaidRentBalance)}", this);
            }

            BroadcastRentStatus();
        }

        private void BroadcastAllStats()
        {
            OnEnergyChanged?.Invoke(_energy, MaxEnergy);
            OnMoodChanged?.Invoke(_mood, MaxMood);
            OnMoneyChanged?.Invoke(_money, 0);
            BroadcastRentStatus();
        }

        private void BroadcastRentStatus()
        {
            long displayAmount = _unpaidRentBalance > 0 ? _unpaidRentBalance : RentAmountPerCycle;
            OnRentStatusChanged?.Invoke(DaysUntilNextRent, displayAmount, IsRentDue);
        }
    }
}
