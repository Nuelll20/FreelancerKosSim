using UnityEngine;

namespace FreelancerSim.Data
{
    /// <summary>
    /// Konfigurasi keseimbangan utama (waktu, stats, uang, tagihan kos 14 hari) berbasis ScriptableObject.
    /// Memungkinkan Peran 3 (Game Designer) mengatur balancing langsung dari Inspector tanpa mengubah kode.
    /// </summary>
    [CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "FreelancerSim/Config/Game Balance Config")]
    public class GameBalanceConfigSO : ScriptableObject
    {
        [Header("Time System (07:00 - 24:00 ~= 8 Menit Real-Time)")]
        [Tooltip("Jam mulai setiap hari (default: 7 = 07:00).")]
        [Range(0, 23)]
        public int DayStartHour = 7;

        [Tooltip("Jam akhir hari (default: 24 = 24:00).")]
        [Range(1, 24)]
        public int DayEndHour = 24;

        [Tooltip("Durasi real-time (menit) untuk menempuh 1 hari game penuh dari DayStartHour ke DayEndHour.")]
        [Min(0.5f)]
        public float RealMinutesPerGameDay = 8f;

        [Header("Player Stats (2 Bar: Energy & Mood)")]
        [Min(10f)]
        public float MaxEnergy = 100f;

        [Min(0f)]
        public float StartingEnergy = 100f;

        [Min(10f)]
        public float MaxMood = 100f;

        [Min(0f)]
        public float StartingMood = 85f;

        [Tooltip("Penurunan Energy pasif per jam waktu game saat player beraktivitas (0 = tanpa drain pasif).")]
        [Min(0f)]
        public float PassiveEnergyDrainPerGameHour = 1.5f;

        [Tooltip("Penurunan Mood pasif per jam waktu game saat player beraktivitas.")]
        [Min(0f)]
        public float PassiveMoodDrainPerGameHour = 1.0f;

        [Header("Sleep Recovery")]
        [Tooltip("Jumlah Energy yang dipulihkan saat tidur di Kasur.")]
        [Min(0f)]
        public float SleepEnergyRestore = 85f;

        [Tooltip("Jumlah Mood yang dipulihkan saat tidur di Kasur.")]
        [Min(0f)]
        public float SleepMoodRestore = 20f;

        [Header("Economy & 14-Day Rent Cycle")]
        [Tooltip("Uang awal anak kos (Rupiah).")]
        [Min(0)]
        public long StartingMoney = 500000;

        [Tooltip("Siklus tagihan kos dalam hari game (default: 14 hari).")]
        [Min(1)]
        public int RentCycleDays = 14;

        [Tooltip("Biaya sewa kos per siklus 14 hari (Rupiah).")]
        [Min(0)]
        public long RentAmount = 750000;

        [Header("YoFood Placeholder (Fase 1 Test)")]
        [Min(0)]
        public long PlaceholderYoFoodPrice = 25000;

        [Min(0f)]
        public float PlaceholderYoFoodEnergy = 35f;

        [Min(0f)]
        public float PlaceholderYoFoodMood = 18f;

        [Tooltip("Waktu tunggu antar YoFood dalam menit game sebelum sampai di Pintu Kos.")]
        [Min(0f)]
        public float PlaceholderYoFoodDeliveryGameMinutes = 15f;
    }
}
