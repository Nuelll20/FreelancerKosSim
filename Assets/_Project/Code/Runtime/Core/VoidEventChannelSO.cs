using System;
using UnityEngine;

namespace FreelancerSim.Core
{
    /// <summary>
    /// ScriptableObject Event Channel tanpa parameter untuk komunikasi decoupled
    /// antar sistem (misal: Laptop dibuka, Player tidur, Pintu diketuk -> didengar oleh UI/Audio/DaySystem).
    /// </summary>
    [CreateAssetMenu(fileName = "NewVoidEventChannel", menuName = "FreelancerSim/Events/Void Event Channel")]
    public class VoidEventChannelSO : ScriptableObject
    {
        public event Action OnEventRaised;

        public void RaiseEvent()
        {
            OnEventRaised?.Invoke();
        }
    }
}
