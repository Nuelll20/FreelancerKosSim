using System;
using UnityEngine;

namespace FreelancerSim.Player
{
    /// <summary>
    /// Abstraksi sumber input player agar FirstPersonController & PlayerInteractor
    /// tidak terikat langsung pada widget UI tertentu (memudahkan ganti skin UI atau tambah gamepad).
    /// </summary>
    public interface IPlayerInputSource
    {
        /// <summary>Input arah gerak horizontal (X = kanan/kiri, Y = maju/mundur) dalam rentang -1..1.</summary>
        Vector2 MoveInput { get; }

        /// <summary>Event saat tombol Interact ditekan.</summary>
        event Action InteractPressed;

        /// <summary>Mengambil delta rotasi kamera dari touch drag (belum dikali sensitivitas).</summary>
        Vector2 ConsumeTouchLookDelta();

        /// <summary>Mengambil delta rotasi kamera dari mouse Editor (belum dikali sensitivitas).</summary>
        Vector2 ConsumeEditorMouseLookDelta();

        /// <summary>Membuang input sisa (berguna saat membuka/menutup UI modal seperti Laptop).</summary>
        void ClearBufferedInputs();
    }
}
