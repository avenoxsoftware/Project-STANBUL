using UnityEngine;

namespace Istanbul1
{
    public class PlayerInteractor : MonoBehaviour
    {
        IInteractable current;

        void Update()
        {
            current = null;
            float best = float.MaxValue;
            Vector3 p = transform.position;
            for (int i = 0; i < Interactables.All.Count; i++)
            {
                var it = Interactables.All[i];
                if (!it.CanInteract) continue;
                Vector3 d = it.InteractionPoint - p;
                float sq = d.sqrMagnitude;
                if (sq < it.InteractionRadius * it.InteractionRadius && sq < best) { best = sq; current = it; }
            }
            var hud = MobileHUDManager.Instance;
            if (hud != null) hud.ShowInteract(current != null, current is IInteractionLabel named ? named.Label : "BİN");
            if (GameInput.Consume(GameAction.Interact) && current != null) current.Interact(this);
        }
    }
}
