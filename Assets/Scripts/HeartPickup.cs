using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HeartPickup : MonoBehaviour
{
    [SerializeField] private float maxHealthIncrease = 20f;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private GameObject pickupEffect;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (!other.TryGetComponent(out PlayerHealth playerHealth) || playerHealth.IsDead)
            return;

        playerHealth.IncreaseHealth(maxHealthIncrease);

        ParticleFX.Play(ParticleEffect.HeartPickup, transform.position);
        AudioManager.PlaySFX(pickupSound);

        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
