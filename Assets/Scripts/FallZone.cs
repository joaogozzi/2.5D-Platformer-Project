using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FallZone : MonoBehaviour
{
    [SerializeField] private float damage = 20f;
    [SerializeField] private Transform returnPoint;
    [SerializeField] private string playerTag = "Player";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (other.TryGetComponent(out PlayerHealth health))
        {
            health.TakeDamage(damage);

            if (health.IsDead)
                return;
        }

        if (returnPoint != null && other.TryGetComponent(out PlayerRespawn respawn))
            respawn.TeleportTo(returnPoint.position);
    }
}