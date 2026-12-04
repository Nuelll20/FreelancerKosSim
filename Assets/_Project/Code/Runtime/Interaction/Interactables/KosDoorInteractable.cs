using System;
using System.Collections;
using FreelancerSim.Core;
using FreelancerSim.Systems;
using UnityEngine;

namespace FreelancerSim.Interaction.Interactables
{
    /// <summary>
    /// Titik Interaksi 3 (Pintu Kos) — menerima & mengambil pesanan YoFood di MVP v1.0,
    /// sekaligus menjadi batas dalam kamar kos (siap dibuka untuk eksplorasi luar kos di update berikutnya).
    /// </summary>
    public class KosDoorInteractable : InteractableBase
    {
        [Header("MVP v1.0 Gate")]
        [Tooltip("True pada MVP v1.0: player tetap di dalam kamar kos (tetap bisa ambil pesanan YoFood di pintu).")]
        [SerializeField] private bool _isLockedForMvp = true;

        [SerializeField] private string _mvpLockedMessage = "Belum ada pesanan YoFood. Eksplorasi luar kos hadir di update berikutnya!";

        [Header("YoFood Integration (Optional - Auto-detect)")]
        [SerializeField] private YoFoodDeliveryService _yoFoodService;

        [Header("Door Animation (Siap untuk Update Selanjutnya)")]
        [Tooltip("Pivot engsel daun pintu (child visual). Opsional.")]
        [SerializeField] private Transform _doorPivot;

        [SerializeField] private float _openAngleY = 85f;
        [Min(0.1f)]
        [SerializeField] private float _openDuration = 0.35f;

        [Header("Decoupled Event Channels (Optional)")]
        [SerializeField] private VoidEventChannelSO _onDoorInteractedChannel;

        private bool _isOpen;
        private Quaternion _closedRotation;
        private Coroutine _doorAnimationRoutine;

        public bool IsLockedForMvp => _isLockedForMvp;
        public bool IsOpen => _isOpen;
        public override KosInteractableType InteractableType => KosInteractableType.Door;

        public override string PromptAction
        {
            get
            {
                if (_yoFoodService != null)
                {
                    if (_yoFoodService.HasArrivedDelivery)
                    {
                        return $"Ambil & Makan {_yoFoodService.ActiveOrder.MealName}";
                    }

                    if (_yoFoodService.State == YoFoodDeliveryState.Delivering)
                    {
                        return "Cek Kurir YoFood";
                    }
                }

                if (_isLockedForMvp)
                {
                    return _promptAction;
                }

                return _isOpen ? "Tutup Pintu Kos" : "Buka Pintu Kos";
            }
        }

        public event Action<KosDoorInteractable> OnDoorInteracted;

        private void Reset()
        {
            _displayName = "Pintu Kos";
            _promptAction = "Periksa Pintu Kos";
        }

        protected override void Awake()
        {
            base.Awake();
            if (_yoFoodService == null)
            {
                _yoFoodService = YoFoodDeliveryService.Instance;
            }

            if (_doorPivot != null)
            {
                _closedRotation = _doorPivot.localRotation;
            }
        }

        public void ConfigureYoFoodService(YoFoodDeliveryService yoFoodService)
        {
            _yoFoodService = yoFoodService;
        }

        public void SetMvpLock(bool isLocked)
        {
            _isLockedForMvp = isLocked;
        }

        public void ConfigureDoorPivot(Transform doorPivot)
        {
            _doorPivot = doorPivot;
            if (_doorPivot != null)
            {
                _closedRotation = _doorPivot.localRotation;
            }
        }

        protected override void OnInteractExecuted(InteractionContext context)
        {
            OnDoorInteracted?.Invoke(this);
            if (_onDoorInteractedChannel != null)
            {
                _onDoorInteractedChannel.RaiseEvent();
            }

            // Prioritas 1: Ambil & makan pesanan YoFood yang sudah tiba di pintu kos
            if (_yoFoodService != null && _yoFoodService.TryPickupAndEat(out YoFoodOrderInfo meal))
            {
                string msg = $"Makan {meal.MealName}! Energy +{Mathf.RoundToInt(meal.EnergyRestore)}, Mood +{Mathf.RoundToInt(meal.MoodRestore)}.";
                Debug.Log($"[KosDoorInteractable] {msg}", this);
                context.ShowFeedback(msg);
                return;
            }

            // Prioritas 2: Info kurir YoFood masih dalam perjalanan
            if (_yoFoodService != null && _yoFoodService.State == YoFoodDeliveryState.Delivering)
            {
                int minsLeft = Mathf.Max(1, Mathf.CeilToInt(_yoFoodService.RemainingDeliveryGameMinutes));
                context.ShowFeedback($"Kurir YoFood sedang menuju kos (~{minsLeft} menit game lagi).");
                return;
            }

            if (_isLockedForMvp)
            {
                Debug.Log("[KosDoorInteractable] Pintu kos terkunci untuk scope MVP v1.0.", this);
                context.ShowFeedback(_mvpLockedMessage);
                return;
            }

            ToggleDoor(context);
        }

        private void ToggleDoor(InteractionContext context)
        {
            _isOpen = !_isOpen;
            context.ShowFeedback(_isOpen ? "Pintu kos dibuka." : "Pintu kos ditutup.");

            if (_doorPivot == null)
            {
                return;
            }

            if (_doorAnimationRoutine != null)
            {
                StopCoroutine(_doorAnimationRoutine);
            }

            Quaternion targetRotation = _isOpen
                ? _closedRotation * Quaternion.Euler(0f, _openAngleY, 0f)
                : _closedRotation;

            _doorAnimationRoutine = StartCoroutine(AnimateDoorRotation(targetRotation));
        }

        private IEnumerator AnimateDoorRotation(Quaternion targetRotation)
        {
            Quaternion startRotation = _doorPivot.localRotation;
            float elapsed = 0f;

            while (elapsed < _openDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _openDuration));
                _doorPivot.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
                yield return null;
            }

            _doorPivot.localRotation = targetRotation;
            _doorAnimationRoutine = null;
        }
    }
}
