using System;
using FreelancerSim.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FreelancerSim.Player
{
    /// <summary>
    /// Menghubungkan kontrol sentuh mobile (VirtualJoystick + TouchLookArea + tombol Interact)
    /// ke sistem FPP, sekaligus menyediakan fallback Keyboard + Klik Kanan Mouse di Unity Editor
    /// menggunakan Unity New Input System agar Programmer mudah testing cepat.
    /// </summary>
    [DefaultExecutionOrder(-120)]
    public class MobileInputRouter : MonoBehaviour, IPlayerInputSource
    {
        public static MobileInputRouter Instance { get; private set; }
        [Header("Mobile Touch UI")]
        [SerializeField] private VirtualJoystick _joystick;
        [SerializeField] private TouchLookArea _touchLookArea;

        [Header("Editor / Desktop Testing (New Input System)")]
        [Tooltip("Aktifkan WASD + tahan Klik Kanan untuk kamera + tombol E untuk Interact di Unity Editor.")]
        [SerializeField] private bool _enableEditorKeyboardMouse = true;

        public event Action InteractPressed;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public Vector2 MoveInput
        {
            get
            {
                Vector2 input = _joystick != null ? _joystick.Direction : Vector2.zero;

#if UNITY_EDITOR || UNITY_STANDALONE
                if (_enableEditorKeyboardMouse && input.sqrMagnitude < 0.001f)
                {
                    input = ReadKeyboardMove();
                }
#endif
                return Vector2.ClampMagnitude(input, 1f);
            }
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (_enableEditorKeyboardMouse && Keyboard.current != null)
            {
                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    TriggerInteract();
                }
            }
#endif
        }

        public Vector2 ConsumeTouchLookDelta()
        {
            return _touchLookArea != null ? _touchLookArea.ConsumeLookDelta() : Vector2.zero;
        }

        public Vector2 ConsumeEditorMouseLookDelta()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (!_enableEditorKeyboardMouse || Mouse.current == null)
            {
                return Vector2.zero;
            }

            if (Mouse.current.rightButton.isPressed)
            {
                return Mouse.current.delta.ReadValue();
            }
#endif
            return Vector2.zero;
        }

        public void ClearBufferedInputs()
        {
            if (_joystick != null)
            {
                _joystick.ResetJoystick();
            }

            if (_touchLookArea != null)
            {
                _touchLookArea.ResetState();
            }
        }

        /// <summary>
        /// Panggil method ini dari Unity Button OnClick atau InteractionHUDController.
        /// </summary>
        public void TriggerInteract()
        {
            InteractPressed?.Invoke();
        }

        /// <summary>
        /// Helper untuk binding lewat kode atau Editor setup tool.
        /// </summary>
        public void BindMobileControls(VirtualJoystick joystick, TouchLookArea touchLookArea)
        {
            _joystick = joystick;
            _touchLookArea = touchLookArea;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        private static Vector2 ReadKeyboardMove()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;

            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            return new Vector2(x, y);
        }
#endif
    }
}
