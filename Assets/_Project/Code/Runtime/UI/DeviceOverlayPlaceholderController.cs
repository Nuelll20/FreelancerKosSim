using FreelancerSim.Interaction.Interactables;
using FreelancerSim.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FreelancerSim.UI
{
    /// <summary>
    /// Controller placeholder UI Fase 1 untuk 2 layar interaktif utama (Laptop & HP HUD).
    /// Memungkinkan Programmer langsung mengetes:
    /// - Pause waktu otomatis saat Laptop / HP terbuka
    /// - Alur YoFood end-to-end (Pesan di HP -> Tiba di Pintu Kos -> Ambil & Makan)
    /// - Pembayaran Tagihan Kos 14 hari dari HP
    /// Nantinya mudah diganti dengan Prefab UI final buatan Peran 3.
    /// </summary>
    public class DeviceOverlayPlaceholderController : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private LaptopInteractable _laptop;
        [SerializeField] private PhoneHudInteractable _phone;
        [SerializeField] private YoFoodDeliveryService _yoFoodService;
        [SerializeField] private PlayerStatsManager _statsManager;
        [SerializeField] private InteractionHUDController _interactionHud;

        [Header("HUD Phone Button")]
        [SerializeField] private Button _openPhoneHudButton;

        [Header("Laptop Placeholder Panel")]
        [SerializeField] private GameObject _laptopPanelRoot;
        [SerializeField] private Button _closeLaptopButton;

        [Header("Phone Placeholder Panel")]
        [SerializeField] private GameObject _phonePanelRoot;
        [SerializeField] private Button _closePhoneButton;
        [SerializeField] private Button _orderYoFoodButton;
        [SerializeField] private Button _payRentButton;
        [SerializeField] private TMP_Text _phoneStatusTmpText;
        [SerializeField] private Text _phoneStatusLegacyText;

        private void Awake()
        {
            if (_laptop == null) _laptop = LaptopInteractable.Instance;
            if (_phone == null) _phone = PhoneHudInteractable.Instance;
            if (_yoFoodService == null) _yoFoodService = YoFoodDeliveryService.Instance;
            if (_statsManager == null) _statsManager = PlayerStatsManager.Instance;
            if (_interactionHud == null) _interactionHud = GetComponent<InteractionHUDController>();
        }

        private void OnEnable()
        {
            if (_laptop != null)
            {
                _laptop.OnLaptopOpened += HandleLaptopOpened;
                _laptop.OnLaptopClosed += HandleLaptopClosed;
            }

            if (_phone != null)
            {
                _phone.OnPhoneOpened += HandlePhoneOpened;
                _phone.OnPhoneClosed += HandlePhoneClosed;
            }

            if (_openPhoneHudButton != null) _openPhoneHudButton.onClick.AddListener(HandleOpenPhoneClicked);
            if (_closeLaptopButton != null) _closeLaptopButton.onClick.AddListener(HandleCloseLaptopClicked);
            if (_closePhoneButton != null) _closePhoneButton.onClick.AddListener(HandleClosePhoneClicked);
            if (_orderYoFoodButton != null) _orderYoFoodButton.onClick.AddListener(HandleOrderYoFoodClicked);
            if (_payRentButton != null) _payRentButton.onClick.AddListener(HandlePayRentClicked);

            if (_laptopPanelRoot != null) _laptopPanelRoot.SetActive(false);
            if (_phonePanelRoot != null) _phonePanelRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (_laptop != null)
            {
                _laptop.OnLaptopOpened -= HandleLaptopOpened;
                _laptop.OnLaptopClosed -= HandleLaptopClosed;
            }

            if (_phone != null)
            {
                _phone.OnPhoneOpened -= HandlePhoneOpened;
                _phone.OnPhoneClosed -= HandlePhoneClosed;
            }

            if (_openPhoneHudButton != null) _openPhoneHudButton.onClick.RemoveListener(HandleOpenPhoneClicked);
            if (_closeLaptopButton != null) _closeLaptopButton.onClick.RemoveListener(HandleCloseLaptopClicked);
            if (_closePhoneButton != null) _closePhoneButton.onClick.RemoveListener(HandleClosePhoneClicked);
            if (_orderYoFoodButton != null) _orderYoFoodButton.onClick.RemoveListener(HandleOrderYoFoodClicked);
            if (_payRentButton != null) _payRentButton.onClick.RemoveListener(HandlePayRentClicked);
        }

        public void Configure(
            LaptopInteractable laptop,
            PhoneHudInteractable phone,
            YoFoodDeliveryService yoFoodService,
            PlayerStatsManager statsManager,
            InteractionHUDController interactionHud,
            Button openPhoneHudButton,
            GameObject laptopPanelRoot,
            Button closeLaptopButton,
            GameObject phonePanelRoot,
            Button closePhoneButton,
            Button orderYoFoodButton,
            Button payRentButton,
            Text phoneStatusLegacyText)
        {
            _laptop = laptop;
            _phone = phone;
            _yoFoodService = yoFoodService;
            _statsManager = statsManager;
            _interactionHud = interactionHud;
            _openPhoneHudButton = openPhoneHudButton;
            _laptopPanelRoot = laptopPanelRoot;
            _closeLaptopButton = closeLaptopButton;
            _phonePanelRoot = phonePanelRoot;
            _closePhoneButton = closePhoneButton;
            _orderYoFoodButton = orderYoFoodButton;
            _payRentButton = payRentButton;
            _phoneStatusLegacyText = phoneStatusLegacyText;
        }

        private void HandleOpenPhoneClicked()
        {
            if (_laptop != null && _laptop.IsOpen)
            {
                return;
            }

            if (_phone != null)
            {
                _phone.TogglePhone();
            }
        }

        private void HandleLaptopOpened(LaptopInteractable laptop)
        {
            if (_laptopPanelRoot != null) _laptopPanelRoot.SetActive(true);
            if (_openPhoneHudButton != null) _openPhoneHudButton.interactable = false;
        }

        private void HandleLaptopClosed(LaptopInteractable laptop)
        {
            if (_laptopPanelRoot != null) _laptopPanelRoot.SetActive(false);
            if (_openPhoneHudButton != null) _openPhoneHudButton.interactable = true;
        }

        private void HandleCloseLaptopClicked()
        {
            if (_laptop != null) _laptop.CloseLaptop();
        }

        private void HandlePhoneOpened(PhoneHudInteractable phone)
        {
            if (_phonePanelRoot != null) _phonePanelRoot.SetActive(true);
            RefreshPhoneStatus();
        }

        private void HandlePhoneClosed(PhoneHudInteractable phone)
        {
            if (_phonePanelRoot != null) _phonePanelRoot.SetActive(false);
        }

        private void HandleClosePhoneClicked()
        {
            if (_phone != null) _phone.ClosePhone();
        }

        private void HandleOrderYoFoodClicked()
        {
            if (_yoFoodService == null)
            {
                return;
            }

            _yoFoodService.TryOrderPlaceholderMeal(out string feedback);
            RefreshPhoneStatus(feedback);
            ShowToast(feedback);
        }

        private void HandlePayRentClicked()
        {
            if (_statsManager == null)
            {
                return;
            }

            if (!_statsManager.IsRentDue)
            {
                string notDueMsg = $"Tagihan kos belum jatuh tempo (H-{_statsManager.DaysUntilNextRent}).";
                RefreshPhoneStatus(notDueMsg);
                ShowToast(notDueMsg);
                return;
            }

            long amount = _statsManager.UnpaidRentBalance;
            if (_statsManager.TryPayRent())
            {
                string paidMsg = $"Tagihan kos {PlayerStatsManager.FormatRupiah(amount)} lunas!";
                RefreshPhoneStatus(paidMsg);
                ShowToast(paidMsg);
            }
            else
            {
                string poorMsg = $"Uang tidak cukup untuk bayar kos ({PlayerStatsManager.FormatRupiah(amount)}).";
                RefreshPhoneStatus(poorMsg);
                ShowToast(poorMsg);
            }
        }

        private void RefreshPhoneStatus(string overrideNote = null)
        {
            string statusText;
            if (!string.IsNullOrEmpty(overrideNote))
            {
                statusText = overrideNote;
            }
            else if (_yoFoodService != null && _yoFoodService.HasArrivedDelivery)
            {
                statusText = $"YoFood: {_yoFoodService.ActiveOrder.MealName} sudah tiba di Pintu Kos!";
            }
            else if (_yoFoodService != null && _yoFoodService.State == YoFoodDeliveryState.Delivering)
            {
                statusText = $"YoFood: Kurir menuju kos (~{Mathf.CeilToInt(_yoFoodService.RemainingDeliveryGameMinutes)} menit game).";
            }
            else
            {
                statusText = "HP Freelancer (Fase 1 Placeholder)\nPesan YoFood atau cek Tagihan Kos di sini.";
            }

            if (_phoneStatusTmpText != null) _phoneStatusTmpText.text = statusText;
            if (_phoneStatusLegacyText != null) _phoneStatusLegacyText.text = statusText;
        }

        private void ShowToast(string message)
        {
            if (_interactionHud != null && !string.IsNullOrEmpty(message))
            {
                _interactionHud.ShowFeedback(message);
            }
        }
    }
}
