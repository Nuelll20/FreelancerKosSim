using UnityEngine;
using UnityEngine.EventSystems;

namespace FreelancerSim.UI
{
    /// <summary>
    /// Virtual Joystick mobile berbasis uGUI EventSystems (multi-touch safe via pointerId).
    /// Bekerja di Android/iOS maupun Unity Editor dengan InputSystemUIInputModule.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;

        [Header("Behavior")]
        [Tooltip("Jarak maksimum pergerakan knob (dalam satuan lokal UI). Jika 0, otomatis memakai setengah lebar background.")]
        [Min(0f)]
        [SerializeField] private float _handleRange = 0f;

        [Tooltip("Deadzone input (0 - 0.5) agar sentuhan kecil tidak membuat karakter bergeser.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _deadZone = 0.08f;

        [Tooltip("Jika aktif, background joystick akan berpindah ke posisi sentuhan awal di dalam area joystick.")]
        [SerializeField] private bool _isFloating = false;

        private RectTransform _containerRect;
        private Vector2 _defaultBackgroundPosition;
        private int _activePointerId = -1;

        /// <summary>
        /// Arah input ter-normalisasi (-1..1 pada X dan Y).
        /// </summary>
        public Vector2 Direction { get; private set; }

        public bool IsPressed => _activePointerId != -1;

        private void Awake()
        {
            _containerRect = transform as RectTransform;
            if (_background != null)
            {
                _defaultBackgroundPosition = _background.anchoredPosition;
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1 || _background == null)
            {
                return;
            }

            _activePointerId = eventData.pointerId;

            if (_isFloating && _containerRect != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _containerRect,
                        eventData.position,
                        eventData.pressEventCamera,
                        out Vector2 localTouchPoint))
                {
                    _background.anchoredPosition = localTouchPoint;
                }
            }

            UpdateHandle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || _background == null)
            {
                return;
            }

            UpdateHandle(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _activePointerId = -1;
            Direction = Vector2.zero;

            if (_handle != null)
            {
                _handle.anchoredPosition = Vector2.zero;
            }

            if (_isFloating && _background != null)
            {
                _background.anchoredPosition = _defaultBackgroundPosition;
            }
        }

        /// <summary>
        /// Helper untuk setup via script/editor tool.
        /// </summary>
        public void ConfigureReferences(RectTransform background, RectTransform handle)
        {
            _background = background;
            _handle = handle;
            if (_background != null)
            {
                _defaultBackgroundPosition = _background.anchoredPosition;
            }
        }

        private void UpdateHandle(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _background,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            float radius = _handleRange > 0f
                ? _handleRange
                : Mathf.Min(_background.rect.width, _background.rect.height) * 0.5f;

            if (radius <= Mathf.Epsilon)
            {
                return;
            }

            Vector2 rawInput = localPoint / radius;
            float magnitude = rawInput.magnitude;

            if (magnitude < _deadZone)
            {
                Direction = Vector2.zero;
            }
            else
            {
                Vector2 clamped = magnitude > 1f ? rawInput / magnitude : rawInput;
                float remappedMag = Mathf.Clamp01((Mathf.Min(magnitude, 1f) - _deadZone) / (1f - _deadZone));
                Direction = clamped.normalized * remappedMag;
            }

            if (_handle != null)
            {
                Vector2 visualOffset = Vector2.ClampMagnitude(localPoint, radius);
                _handle.anchoredPosition = visualOffset;
            }
        }
    }
}
