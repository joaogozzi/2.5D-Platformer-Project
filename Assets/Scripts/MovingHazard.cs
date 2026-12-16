using UnityEngine;

/// <summary>
/// Perigo que atravessa a arena em linha reta: a onda de choque da fase 1 e
/// os feixes da fase 3 do boss. Use um prefab por tipo, com um Collider2D
/// marcado como "Is Trigger". Quem cria chama Launch(direção).
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class MovingHazard : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private float lifeTime = 5f;

    [Header("Damage")]
    [SerializeField] private float damage = 15f;
    [SerializeField] private string playerTag = "Player";
    // Onda de choque some ao acertar; feixe continua atravessando.
    [SerializeField] private bool destroyOnHit = true;

    private Rigidbody2D body;
    private float direction = 1f;

    public float Speed => speed;

    private void Awake()
    {
        // Kinematic: movido pelo script, sem gravidade, mas ainda gera eventos de trigger.
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Launch(float newDirection)
    {
        direction = newDirection >= 0f ? 1f : -1f;

        // Espelha o visual para apontar na direção do movimento.
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    // Corpo kinematic se move pela física com MovePosition, no FixedUpdate.
    private void FixedUpdate()
    {
        body.MovePosition(body.position + Vector2.right * (direction * speed * Time.fixedDeltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (other.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage);

        if (destroyOnHit)
            Destroy(gameObject);
    }
}
