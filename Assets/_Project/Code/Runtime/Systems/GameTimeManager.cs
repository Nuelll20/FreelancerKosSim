using System;
using System.Collections.Generic;
using FreelancerSim.Core;
using FreelancerSim.Data;
using UnityEngine;

namespace FreelancerSim.Systems
{
    /// <summary>
    /// Mengelola waktu real-time pelan dalam kamar kos (07:00 - 24:00 ~= 8 menit real-time),
    /// sistem pause bertumpuk berbasis sumber (Laptop, HP, Interview, dll),
    /// serta event pergantian hari.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class GameTimeManager : MonoBehaviour
    {
        public static GameTimeManager Instance { get; private set; }
        [Header("Configuration")]
        [SerializeField] private GameBalanceConfigSO _config;

        [Header("Midnight Behavior")]
        [Tooltip("Jika aktif, saat jam menyentuh 24:00 waktu berhenti di 24:00 dan memicu OnMidnightReached (agar player tidur / sistem auto-sleep menangani).")]
        [SerializeField] private bool _stopClockAtMidnight = true;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onDayChangedChannel;
        [SerializeField] private VoidEventChannelSO _onMidnightReachedChannel;

        private readonly HashSet<string> _pauseSources = new HashSet<string>();

        private int _currentDay = 1;
        private float _currentTimeMinutes;
        private int _lastBroadcastMinute = -1;
        private bool _midnightTriggeredToday;

        public int CurrentDay => _currentDay;
        public int CurrentHour => Mathf.FloorToInt(_currentTimeMinutes / 60f);
        public int CurrentMinute => Mathf.FloorToInt(_currentTimeMinutes % 60f);
        public float CurrentTimeMinutes => _currentTimeMinutes;
        public bool IsPaused => _pauseSources.Count > 0;
        public bool HasReachedMidnight => _midnightTriggeredToday;

        private int DayStartHour => _config != null ? _config.DayStartHour : 7;
        private int DayEndHour => _config != null ? _config.DayEndHour : 24;
        private float RealMinutesPerGameDay => _config != null ? _config.RealMinutesPerGameDay : 8f;

        /// <summary>
        /// Jumlah menit waktu game yang berlalu setiap 1 detik waktu nyata.
        /// Default: (24 - 7) * 60 / (8 * 60) = 1020 / 480 = 2.125 menit game per detik real-time.
        /// </summary>
        public float GameMinutesPerRealSecond
        {
            get
            {
                float totalGameMinutes = Mathf.Max(60f, (DayEndHour - DayStartHour) * 60f);
                float totalRealSeconds = Mathf.Max(1f, RealMinutesPerGameDay * 60f);
                return totalGameMinutes / totalRealSeconds;
            }
        }

        /// <summary>Dipanggil tiap menit game berubah. Parameter: (hour, minute).</summary>
        public event Action<int, int> OnTimeChanged;

        /// <summary>Dipanggil tiap frame saat waktu berjalan (mengirim delta jam game untuk drain pasif/delivery timer).</summary>
        public event Action<float> OnGameMinutesProgressed;

        /// <summary>Dipanggil tepat sebelum hari berganti. Parameter: hari yang selesai.</summary>
        public event Action<int> OnDayEnded;

        /// <summary>Dipanggil saat hari baru dimulai pada jam 07:00. Parameter: nomor hari baru.</summary>
        public event Action<int> OnDayStarted;

        /// <summary>Dipanggil sekali per hari ketika waktu mencapai 24:00.</summary>
        public event Action OnMidnightReached;

        /// <summary>Dipanggil saat status pause berubah (true = paused, false = running).</summary>
        public event Action<bool> OnPauseStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameTimeManager] Ditemukan lebih dari satu instance di scene.", this);
            }

            Instance = this;
            InitializeDay(_currentDay, broadcastEvents: false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            BroadcastCurrentTime(force: true);
            OnDayStarted?.Invoke(_currentDay);
        }

        private void Update()
        {
            if (IsPaused)
            {
                return;
            }

            if (_stopClockAtMidnight && _midnightTriggeredToday)
            {
                return;
            }

            float deltaGameMinutes = Time.deltaTime * GameMinutesPerRealSecond;
            AdvanceInternal(deltaGameMinutes);
        }

        /// <summary>
        /// Menambah atau menghapus alasan pause (misal "Laptop", "Phone", "Interview", "PauseMenu").
        /// Aman terhadap beberapa UI yang terbuka bersamaan.
        /// </summary>
        public void SetPauseSource(string sourceId, bool paused)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                sourceId = "Default";
            }

            bool wasPaused = IsPaused;

            if (paused)
            {
                _pauseSources.Add(sourceId);
            }
            else
            {
                _pauseSources.Remove(sourceId);
            }

            if (wasPaused != IsPaused)
            {
                OnPauseStateChanged?.Invoke(IsPaused);
            }
        }

        public void ClearAllPauses()
        {
            bool wasPaused = IsPaused;
            _pauseSources.Clear();
            if (wasPaused)
            {
                OnPauseStateChanged?.Invoke(false);
            }
        }

        /// <summary>
        /// Memajukan waktu secara manual (misal setelah mengerjakan sesi proyek / istirahat singkat).
        /// </summary>
        public void AdvanceTimeMinutes(float gameMinutes)
        {
            if (gameMinutes <= 0f)
            {
                return;
            }

            AdvanceInternal(gameMinutes);
        }

        /// <summary>
        /// Mengakhiri hari ini (dipanggil oleh Kasur saat player tidur) dan memulai hari berikutnya jam 07:00.
        /// </summary>
        public void AdvanceToNextDay()
        {
            int endedDay = _currentDay;
            OnDayEnded?.Invoke(endedDay);

            _currentDay++;
            InitializeDay(_currentDay, broadcastEvents: true);

            if (_onDayChangedChannel != null)
            {
                _onDayChangedChannel.RaiseEvent();
            }

            Debug.Log($"[GameTimeManager] Hari berganti: Hari {endedDay} -> Hari {_currentDay} ({GetFormattedTime()}).", this);
        }

        /// <summary>
        /// Untuk sistem Save/Load di Sprint selanjutnya.
        /// </summary>
        public void RestoreState(int day, float timeMinutes)
        {
            _currentDay = Mathf.Max(1, day);
            float minMinutes = DayStartHour * 60f;
            float maxMinutes = DayEndHour * 60f;
            _currentTimeMinutes = Mathf.Clamp(timeMinutes, minMinutes, maxMinutes);
            _midnightTriggeredToday = _currentTimeMinutes >= maxMinutes - 0.001f;
            _lastBroadcastMinute = -1;

            BroadcastCurrentTime(force: true);
            OnDayStarted?.Invoke(_currentDay);
        }

        public string GetFormattedTime()
        {
            int hour = CurrentHour;
            int minute = CurrentMinute;
            return $"{hour:00}:{minute:00}";
        }

        public void Configure(GameBalanceConfigSO config)
        {
            _config = config;
        }

        private void InitializeDay(int dayNumber, bool broadcastEvents)
        {
            _currentDay = Mathf.Max(1, dayNumber);
            _currentTimeMinutes = DayStartHour * 60f;
            _midnightTriggeredToday = false;
            _lastBroadcastMinute = -1;

            if (broadcastEvents)
            {
                BroadcastCurrentTime(force: true);
                OnDayStarted?.Invoke(_currentDay);
            }
        }

        private void AdvanceInternal(float deltaGameMinutes)
        {
            float endMinutes = DayEndHour * 60f;
            float previousTime = _currentTimeMinutes;
            _currentTimeMinutes = Mathf.Min(_currentTimeMinutes + deltaGameMinutes, endMinutes);

            float actualDelta = _currentTimeMinutes - previousTime;
            if (actualDelta > 0f)
            {
                OnGameMinutesProgressed?.Invoke(actualDelta);
            }

            BroadcastCurrentTime(force: false);

            if (!_midnightTriggeredToday && _currentTimeMinutes >= endMinutes - 0.001f)
            {
                _midnightTriggeredToday = true;
                OnMidnightReached?.Invoke();
                if (_onMidnightReachedChannel != null)
                {
                    _onMidnightReachedChannel.RaiseEvent();
                }

                Debug.Log($"[GameTimeManager] Sudah jam {GetFormattedTime()}! Waktunya tidur di kasur.", this);
            }
        }

        private void BroadcastCurrentTime(bool force)
        {
            int totalWholeMinutes = Mathf.FloorToInt(_currentTimeMinutes);
            if (!force && totalWholeMinutes == _lastBroadcastMinute)
            {
                return;
            }

            _lastBroadcastMinute = totalWholeMinutes;
            OnTimeChanged?.Invoke(CurrentHour, CurrentMinute);
        }
    }
}
