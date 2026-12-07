using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RechargePickup : MonoBehaviour, IInteractable
{
    [SerializeField] private Orb orb;
    [SerializeField] private float rechargeAmount = 15f;
    [SerializeField] private bool consumeOnPickup = true;
    [SerializeField] private bool autoCollectOnTouch = true;

    public string InteractionPrompt => "Collect";

    private void Awake()
    {
        if (orb == null) orb = FindFirstObjectByType<Orb>();
        if (orb == null) Debug.LogWarning("[RechargePickup] No Orb found in the scene.", this);
    }

    // Don't waste the pickup if the orb is already full.
    public bool CanInteract(GameObject interactor) => orb != null && !orb.isFull;

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        if (orb.Recharge(rechargeAmount) <= 0f) return;

        // Destroyed (not just hidden) so the spawner's slot becomes free again
        if (consumeOnPickup) Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (autoCollectOnTouch && other.CompareTag("Player")) Interact(other.gameObject);
    }
}
