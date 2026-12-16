using UnityEngine;

/// <summary>
/// Salva o ponto de respawn quando o player encosta. Coloque num GameObject
/// com um Collider2D marcado como "Is Trigger" (ex: a estátua do hub).
/// Se Respawn Point estiver vazio, o player volta na posição do próprio checkpoint.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool healOnActivate = false;
    [SerializeField] private string playerTag = "Player";

    [Header("Feedback")]
    [SerializeField] private GameObject activeVisual;

    [Header("Audio")]
    [SerializeField] private AudioClip activateSound;

    private bool activated;

    private void Awake()
    {
        if (activeVisual != null)
            activeVisual.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (other.TryGetComponent(out PlayerRespawn respawn))
            respawn.SetCheckpoint(respawnPoint != null ? respawnPoint.position : transform.position);

        if (healOnActivate && other.TryGetComponent(out PlayerHealth health))
            health.Heal(health.MaxHealth);

        if (activeVisual != null)
            activeVisual.SetActive(true);

        // Brilho só na primeira vez que o checkpoint é ativado.
        if (!activated)
        {
            ParticleFX.Play(ParticleEffect.Sparkle, transform.position + Vector3.up * 0.8f);
            AudioManager.PlaySFX(activateSound);
        }

        activated = true;
    }
}
