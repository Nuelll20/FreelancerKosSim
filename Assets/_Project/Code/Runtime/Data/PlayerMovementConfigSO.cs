using UnityEngine;

namespace FreelancerSim.Data
{
    /// <summary>
    /// Konfigurasi gerakan & kamera FPP berbasis ScriptableObject.
    /// Memudahkan tuning/balancing rasa gerak mobile tanpa menyentuh kode.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "FreelancerSim/Config/Player Movement Config")]
    public class PlayerMovementConfigSO : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Kecepatan berjalan di dalam kamar kos (meter/detik).")]
        [Min(0.5f)]
        public float MoveSpeed = 3.0f;

        [Tooltip("Percepatan transisi kecepatan agar gerakan joystick terasa mulus.")]
        [Min(1f)]
        public float MovementSmoothSpeed = 14f;

        [Tooltip("Gaya gravitasi karakter.")]
        public float Gravity = -19.62f;

        [Header("Camera Look")]
        [Tooltip("Sensitivitas drag layar sentuh di Android/iOS (derajat per pixel ter-normalisasi).")]
        [Min(0.01f)]
        public float TouchLookSensitivity = 0.22f;

        [Tooltip("Sensitivitas mouse kanan di Unity Editor untuk testing cepat.")]
        [Min(0.01f)]
        public float EditorMouseSensitivity = 0.18f;

        [Tooltip("Batas sudut pandang kamera ke bawah (derajat).")]
        [Range(-89f, 0f)]
        public float MinPitch = -70f;

        [Tooltip("Batas sudut pandang kamera ke atas (derajat).")]
        [Range(0f, 89f)]
        public float MaxPitch = 75f;

        [Header("Subtle Head Bob (Optional)")]
        public bool EnableHeadBob = true;

        [Min(0f)]
        public float HeadBobFrequency = 8.5f;

        [Min(0f)]
        public float HeadBobAmplitude = 0.025f;
    }
}
