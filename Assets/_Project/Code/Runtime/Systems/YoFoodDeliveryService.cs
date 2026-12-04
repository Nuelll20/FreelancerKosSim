using System;
using FreelancerSim.Core;
using FreelancerSim.Data;
using UnityEngine;

namespace FreelancerSim.Systems
{
    public enum YoFoodDeliveryState
    {
        None = 0,
        Delivering = 1,
        ArrivedAtDoor = 2
    }

    public readonly struct YoFoodOrderInfo
    {
        public string MealName { get; }
        public long Price { get; }
        public float EnergyRestore { get; }
        public float MoodRestore { get; }

        public YoFoodOrderInfo(string mealName, long price, float energyRestore, float moodRestore)
        {
            MealName = mealName;
            Price = price;
            EnergyRestore = energyRestore;
            MoodRestore = moodRestore;
        }
    }

    /// <summary>
    /// Mengelola siklus YoFood secara decoupled:
    /// Pesan di HP -> timer pengiriman mengikuti waktu game -> tiba di Pintu Kos -> ambil & makan.
    /// Pada Fase 2+, overload TryOrderMeal siap menerima data langsung dari YoFoodItemSO.
    /// </summary>
    [DefaultExecutionOrder(-120)]
    public class YoFoodDeliveryService : MonoBehaviour
    {
        public static YoFoodDeliveryService Instance { get; private set; }
        [Header("References")]
        [SerializeField] private GameBalanceConfigSO _config;
        [SerializeField] private GameTimeManager _timeManager;
        [SerializeField] private PlayerStatsManager _statsManager;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onDeliveryArrivedChannel;

        private YoFoodDeliveryState _state = YoFoodDeliveryState.None;
        private YoFoodOrderInfo _activeOrder;
        private float _remainingDeliveryGameMinutes;

        public YoFoodDeliveryState State => _state;
        public YoFoodOrderInfo ActiveOrder => _activeOrder;
        public float RemainingDeliveryGameMinutes => _remainingDeliveryGameMinutes;
        public bool HasActiveOrder => _state != YoFoodDeliveryState.None;
        public bool HasArrivedDelivery => _state == YoFoodDeliveryState.ArrivedAtDoor;

        public event Action<YoFoodOrderInfo> OnOrderPlaced;
        public event Action<YoFoodOrderInfo> OnDeliveryArrived;
        public event Action<YoFoodOrderInfo> OnDeliveryPickedUp;
        public event Action<string> OnDeliveryNotification;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[YoFoodDeliveryService] Ditemukan lebih dari satu instance di scene.", this);
            }

            Instance = this;

            if (_timeManager == null) _timeManager = GameTimeManager.Instance;
            if (_statsManager == null) _statsManager = PlayerStatsManager.Instance;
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
            }
        }

        private void OnDisable()
        {
            if (_timeManager != null)
            {
                _timeManager.OnGameMinutesProgressed -= HandleGameMinutesProgressed;
            }
        }

        public bool TryOrderPlaceholderMeal(out string feedbackMessage)
        {
            long price = _config != null ? _config.PlaceholderYoFoodPrice : 25000;
            float energy = _config != null ? _config.PlaceholderYoFoodEnergy : 35f;
            float mood = _config != null ? _config.PlaceholderYoFoodMood : 18f;
            float deliveryMinutes = _config != null ? _config.PlaceholderYoFoodDeliveryGameMinutes : 15f;

            return TryOrderMeal(
                "Paket Ayam Geprek Kos",
                price,
                energy,
                mood,
                deliveryMinutes,
                out feedbackMessage);
        }

        public bool TryOrderMeal(
            string mealName,
            long price,
            float energyRestore,
            float moodRestore,
            float deliveryGameMinutes,
            out string feedbackMessage)
        {
            if (_state == YoFoodDeliveryState.Delivering)
            {
                feedbackMessage = $"Pesanan {_activeOrder.MealName} masih diantar kurir YoFood.";
                return false;
            }

            if (_state == YoFoodDeliveryState.ArrivedAtDoor)
            {
                feedbackMessage = $"Pesanan {_activeOrder.MealName} sudah menunggu di Pintu Kos! Ambil dulu ya.";
                return false;
            }

            if (_statsManager != null && !_statsManager.TrySpendMoney(price))
            {
                feedbackMessage = $"Uang tidak cukup! Butuh {PlayerStatsManager.FormatRupiah(price)}.";
                return false;
            }

            _activeOrder = new YoFoodOrderInfo(mealName, price, energyRestore, moodRestore);
            _remainingDeliveryGameMinutes = Mathf.Max(0f, deliveryGameMinutes);

            if (_remainingDeliveryGameMinutes <= 0.01f)
            {
                _state = YoFoodDeliveryState.ArrivedAtDoor;
                OnOrderPlaced?.Invoke(_activeOrder);
                NotifyDeliveryArrived();
                feedbackMessage = $"{mealName} sudah sampai di Pintu Kos!";
            }
            else
            {
                _state = YoFoodDeliveryState.Delivering;
                OnOrderPlaced?.Invoke(_activeOrder);
                feedbackMessage = $"Memesan {mealName} ({PlayerStatsManager.FormatRupiah(price)}). Tiba di Pintu Kos dalam ~{Mathf.CeilToInt(_remainingDeliveryGameMinutes)} menit game.";
            }

            return true;
        }

        public bool TryPickupAndEat(out YoFoodOrderInfo consumedOrder)
        {
            if (_state != YoFoodDeliveryState.ArrivedAtDoor)
            {
                consumedOrder = default;
                return false;
            }

            consumedOrder = _activeOrder;
            _state = YoFoodDeliveryState.None;
            _remainingDeliveryGameMinutes = 0f;

            if (_statsManager != null)
            {
                _statsManager.ModifyEnergy(consumedOrder.EnergyRestore);
                _statsManager.ModifyMood(consumedOrder.MoodRestore);
            }

            OnDeliveryPickedUp?.Invoke(consumedOrder);
            return true;
        }

        public void Configure(GameBalanceConfigSO config, GameTimeManager timeManager, PlayerStatsManager statsManager)
        {
            _config = config;
            _timeManager = timeManager;
            _statsManager = statsManager;
        }

        private void HandleGameMinutesProgressed(float deltaGameMinutes)
        {
            if (_state != YoFoodDeliveryState.Delivering)
            {
                return;
            }

            _remainingDeliveryGameMinutes -= deltaGameMinutes;
            if (_remainingDeliveryGameMinutes <= 0f)
            {
                _remainingDeliveryGameMinutes = 0f;
                _state = YoFoodDeliveryState.ArrivedAtDoor;
                NotifyDeliveryArrived();
            }
        }

        private void NotifyDeliveryArrived()
        {
            string message = $"YoFood tiba! Ambil {_activeOrder.MealName} di Pintu Kos.";
            Debug.Log($"[YoFoodDeliveryService] {message}", this);

            OnDeliveryArrived?.Invoke(_activeOrder);
            OnDeliveryNotification?.Invoke(message);

            if (_onDeliveryArrivedChannel != null)
            {
                _onDeliveryArrivedChannel.RaiseEvent();
            }
        }
    }
}
