using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class Hostage : MonoBehaviour
{
    private bool rescued;
    private void OnTriggerEnter(Collider other)
    {
        if (rescued || !GameState.IsPlaying || !other.CompareTag("Player")) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;
        rescued = true;
        player.GetComponent<HostageCarrier>().Collect(this);
    }
}
