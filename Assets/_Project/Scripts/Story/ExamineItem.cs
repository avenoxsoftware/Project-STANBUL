using System;
using UnityEngine;

namespace Istanbul1
{
    /// Alınabilen/incelenebilen nesne (otel eşyaları, görev paketi).
    public class ExamineItem : MonoBehaviour, IInteractable, IInteractionLabel
    {
        public string buttonLabel = "İNCELE";
        [TextArea] public string thought;
        public float radius = 1.6f;

        public event Action<ExamineItem> Collected;

        public bool CanInteract => isActiveAndEnabled;
        public Vector3 InteractionPoint => transform.position;
        public float InteractionRadius => radius;
        public string Label => buttonLabel;

        void OnEnable() => Interactables.All.Add(this);
        void OnDisable() => Interactables.All.Remove(this);

        public void Interact(PlayerInteractor who)
        {
            if (!string.IsNullOrEmpty(thought) && SubtitleUI.Instance != null)
                SubtitleUI.Instance.Show(thought, 3.5f);
            gameObject.SetActive(false);
            Collected?.Invoke(this);
        }
    }
}
