using UnityEngine;
using UnityEngine.EventSystems;

namespace FreelancerSim.UI
{
    /// <summary>
    /// Area sentuh transparan (umumnya sisi kanan layar) untuk memutar kamera FPP.
    /// Melacak satu pointerId secara independen agar tidak bentrok dengan VirtualJoystick.
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("DPI Normalization")]
        [Tooltip("Menormalkan kecepatan geser terhadap kerapatan layar (DPI) agar konsisten di berbagai HP Android.")]
        [SerializeField] private bool _normalizeByDpi = true;

        [Tooltip("Referensi DPI standar (Android mdpi = 160).")]
        [Min(72f)]
        [SerializeField] private float _referenceDpi = 160f;

        private int _activePointerId = -1;
        private Vector2 _accumulatedDelta;

        public bool IsDragging => _activePointerId != -1;

        private void OnDisable()
        {
            ResetState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1)
            {
                return;
            }

            _activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            float scale = 1f;
            if (_normalizeByDpi && Screen.dpi > 0f)
            {
                scale = _referenceDpi / Screen.dpi;
            }

            _accumulatedDelta += eventData.delta * scale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            _activePointerId = -1;
        }

        /// <summary>
        /// Mengambil delta geser kamera yang terkumpul sejak frame sebelumnya lalu me-reset nilainya.
        /// </summary>
        public Vector2 ConsumeLookDelta()
        {
            Vector2 delta = _accumulatedDelta;
            _accumulatedDelta = Vector2.zero;
            return delta;
        }

        public void ResetState()
        {
            _activePointerId = -1;
            _accumulatedDelta = Vector2.zero;
        }
    }
}
