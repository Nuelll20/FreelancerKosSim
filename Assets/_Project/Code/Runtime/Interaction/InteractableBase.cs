using UnityEngine;
using UnityEngine.Events;

namespace FreelancerSim.Interaction
{
    /// <summary>
    /// Base class modular untuk semua objek interaksi di kamar kos.
    /// Dirancang untuk pola Prefab "Root Logic + Child Visual":
    /// taruh script ini di Root Prefab; 3D Artist bebas mengganti child mesh tanpa merusak interaksi.
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour, IInteractable
    {
        [Header("Interactable Info")]
        [SerializeField] protected string _displayName = "Objek Kos";
        [SerializeField] protected string _promptAction = "Interaksi";
        [SerializeField] protected bool _isInteractable = true;
        [SerializeField] protected string _disabledReason = "Tidak bisa digunakan saat ini.";

        [Header("Visual Feedback (Optional - Diisi 3D Artist / UI)")]
        [Tooltip("Objek highlight/outline opsional yang otomatis menyala saat dilihat player.")]
        [SerializeField] private GameObject _highlightVisual;

        [Header("Unity Events (Optional Hook untuk Audio/VFX)")]
        [SerializeField] private UnityEvent _onFocused;
        [SerializeField] private UnityEvent _onUnfocused;
        [SerializeField] private UnityEvent _onInteracted;

        public virtual string DisplayName => _displayName;
        public virtual string PromptAction => _promptAction;
        public abstract KosInteractableType InteractableType { get; }

        protected virtual void Awake()
        {
            if (_highlightVisual != null)
            {
                _highlightVisual.SetActive(false);
            }
        }

        public virtual bool CanInteract(InteractionContext context)
        {
            return _isInteractable;
        }

        public virtual string GetDisabledReason(InteractionContext context)
        {
            return _disabledReason;
        }

        public void Interact(InteractionContext context)
        {
            if (!CanInteract(context))
            {
                context.ShowFeedback(GetDisabledReason(context));
                return;
            }

            OnInteractExecuted(context);
            _onInteracted?.Invoke();
        }

        public virtual void OnFocusEnter()
        {
            if (_highlightVisual != null)
            {
                _highlightVisual.SetActive(true);
            }

            _onFocused?.Invoke();
        }

        public virtual void OnFocusExit()
        {
            if (_highlightVisual != null)
            {
                _highlightVisual.SetActive(false);
            }

            _onUnfocused?.Invoke();
        }

        public void SetInteractable(bool isInteractable, string disabledReason = null)
        {
            _isInteractable = isInteractable;
            if (!string.IsNullOrEmpty(disabledReason))
            {
                _disabledReason = disabledReason;
            }
        }

        protected abstract void OnInteractExecuted(InteractionContext context);
    }
}
