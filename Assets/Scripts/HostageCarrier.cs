using System.Collections.Generic;
using UnityEngine;

public sealed class HostageCarrier : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    [SerializeField] private RescueGameManager gameManager;
    private readonly List<Transform> carried = new();
    public int CarriedCount => carried.Count;

    public void Initialize(GameConfig gameConfig, RescueGameManager manager)
    { config = gameConfig; gameManager = manager; }

    public void Collect(Hostage hostage)
    {
        if (hostage == null || carried.Count >= config.MaximumHostages) return;
        Transform item = hostage.transform;
        item.SetParent(transform, false);
        item.localPosition = new Vector3(0f, 1.1f + carried.Count * config.HostageSpacing, -0.4f);
        item.localRotation = Quaternion.identity;
        SphereCollider collider = item.GetComponent<SphereCollider>();
        if (collider != null) collider.enabled = false;
        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body != null) Destroy(body);
        carried.Add(item);
        gameManager.RegisterRescue();
    }

    public int DeliverAll(Transform deliveryPoint, Transform savedHostageRoot, int firstDeliverySlot)
    {
        if (deliveryPoint == null || savedHostageRoot == null || carried.Count == 0) return 0;
        int delivered = carried.Count;
        for (int i = 0; i < delivered; i++)
        {
            Transform hostage = carried[i];
            hostage.SetParent(savedHostageRoot, true);
            int slot = firstDeliverySlot + i;
            int column = slot % 5;
            int row = slot / 5;
            float horizontalOffset = (column - 2) * 0.85f;
            float depthOffset = (row - 0.5f) * 0.85f;
            hostage.position = deliveryPoint.position +
                               deliveryPoint.right * horizontalOffset +
                               deliveryPoint.forward * depthOffset +
                               Vector3.up * 0.85f;
            hostage.rotation = Quaternion.identity;
            hostage.localScale = Vector3.one * 0.65f;
            Collider[] colliders = hostage.GetComponentsInChildren<Collider>(true);
            foreach (Collider itemCollider in colliders) itemCollider.enabled = false;
            Rigidbody body = hostage.GetComponent<Rigidbody>();
            if (body != null) Destroy(body);
        }
        carried.Clear();
        for (int i = 0; i < delivered; i++) gameManager.RegisterSaved();
        return delivered;
    }
}
