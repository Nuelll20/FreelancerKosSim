using System;
using FreelancerSim.Player;
using UnityEngine;

namespace FreelancerSim.Interaction
{
    public enum KosInteractableType
    {
        Generic = 0,
        Laptop = 1,
        PhoneHud = 2,
        Door = 3,
        Bed = 4,
        RoomProp = 5
    }

    /// <summary>
    /// Data konteks yang dikirim dari PlayerInteractor ke objek IInteractable saat interaksi.
    /// Menghindari ketergantungan global/Singleton.
    /// </summary>
    public readonly struct InteractionContext
    {
        public GameObject InteractorObject { get; }
        public PlayerInteractor Interactor { get; }
        public FirstPersonController PlayerController { get; }
        private readonly Action<string> _showFeedback;

        public InteractionContext(
            GameObject interactorObject,
            PlayerInteractor interactor,
            FirstPersonController playerController,
            Action<string> showFeedback)
        {
            InteractorObject = interactorObject;
            Interactor = interactor;
            PlayerController = playerController;
            _showFeedback = showFeedback;
        }

        public void ShowFeedback(string message)
        {
            if (!string.IsNullOrEmpty(message))
            {
                _showFeedback?.Invoke(message);
            }
        }
    }

    /// <summary>
    /// Kontrak utama untuk semua objek kamar kos yang bisa diinteraksikan oleh player
    /// (Laptop, Kasur, Pintu Kos, dan props masa depan).
    /// </summary>
    public interface IInteractable
    {
        string DisplayName { get; }
        string PromptAction { get; }
        KosInteractableType InteractableType { get; }

        bool CanInteract(InteractionContext context);
        string GetDisabledReason(InteractionContext context);

        void Interact(InteractionContext context);
        void OnFocusEnter();
        void OnFocusExit();
    }
}
