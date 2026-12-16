using UnityEngine;

/// <summary>
/// Vira o sprite (flipX) para o lado em que o personagem anda. Parado, olha
/// para o alvo (ex: o player). Os sprites são desenhados olhando para a direita.
/// </summary>
public class SpriteFaceDirection : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Transform lookTarget;
    [SerializeField] private float moveThreshold = 0.2f;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (body == null)
            body = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        if (spriteRenderer == null)
            return;

        float vx = body != null ? body.linearVelocity.x : 0f;

        if (Mathf.Abs(vx) > moveThreshold)
            spriteRenderer.flipX = vx < 0f;
        else if (lookTarget != null)
            spriteRenderer.flipX = lookTarget.position.x < transform.position.x;
    }
}
