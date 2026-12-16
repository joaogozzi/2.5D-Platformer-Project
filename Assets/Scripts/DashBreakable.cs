using UnityEngine;

/// <summary>
/// Parede de papelão que só quebra quando o player bate nela dando dash.
/// É o "portão" da habilidade Dash. Precisa de um Collider2D sólido (não trigger).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DashBreakable : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private GameObject breakEffect;

    [Header("Audio")]
    [SerializeField] private AudioClip breakSound;

    private bool broken;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryBreak(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryBreak(collision.collider);
    }

    private void TryBreak(Collider2D other)
    {
        if (broken || !other.CompareTag(playerTag))
            return;

        if (!other.TryGetComponent(out PlayerCharacterController controller))
            return;

        if (controller.currentState != PlayerCharacterController.PlayerState.Dashing)
            return;

        broken = true;

        // Explosão de papelão ao longo da parede inteira.
        Bounds bounds = GetComponent<Collider2D>().bounds;
        int pieces = Mathf.Clamp(Mathf.RoundToInt(bounds.size.y / 1.2f), 1, 5);

        for (int i = 0; i < pieces; i++)
        {
            float y = Mathf.Lerp(bounds.min.y + 0.4f, bounds.max.y - 0.4f, pieces == 1 ? 0.5f : i / (float)(pieces - 1));
            ParticleFX.Play(ParticleEffect.CardboardBurst, new Vector3(bounds.center.x, y, 0f), 1.3f);
        }

        CameraShake.Shake(0.15f, 0.2f);
        AudioManager.PlaySFX(breakSound);

        if (breakEffect != null)
            Instantiate(breakEffect, transform.position, Quaternion.identity);

        gameObject.SetActive(false);
    }
}
