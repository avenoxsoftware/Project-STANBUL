using System.Collections.Generic;
using UnityEngine;

namespace Istanbul1
{
    public interface IInteractable
    {
        bool CanInteract { get; }
        Vector3 InteractionPoint { get; }
        float InteractionRadius { get; }
        void Interact(PlayerInteractor who);
    }

    /// Etkileşim butonunda "BİN" dışında bir yazı isteyen nesneler için
    public interface IInteractionLabel
    {
        string Label { get; }
    }

    /// Fizik sorgusu gerektirmeyen, tahsissiz etkileşim listesi.
    public static class Interactables
    {
        public static readonly List<IInteractable> All = new List<IInteractable>(16);
    }
}
