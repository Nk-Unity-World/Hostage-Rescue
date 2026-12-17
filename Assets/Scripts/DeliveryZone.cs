using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class DeliveryZone : MonoBehaviour
{
    private int deliveredCount;
    private Transform savedHostageRoot;

    private void OnTriggerEnter(Collider other)
    {
        TryDeliver(other);
    }

    private void OnTriggerStay(Collider other) => TryDeliver(other);

    private void TryDeliver(Collider other)
    {
        if (other == null) return;
        HostageCarrier carrier = other.GetComponentInParent<HostageCarrier>();
        if (carrier != null && carrier.CarriedCount > 0)
            deliveredCount += carrier.DeliverAll(transform, GetSavedHostageRoot(), deliveredCount);
    }

    private Transform GetSavedHostageRoot()
    {
        if (savedHostageRoot != null) return savedHostageRoot;

        GameObject displayRoot = new GameObject("Saved Hostages");
        savedHostageRoot = displayRoot.transform;
        savedHostageRoot.SetPositionAndRotation(transform.position, Quaternion.identity);
        savedHostageRoot.localScale = Vector3.one;
        return savedHostageRoot;
    }
}
