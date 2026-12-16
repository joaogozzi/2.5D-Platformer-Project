using UnityEngine;

/// <summary>
/// Projétil simples (bolinha de papel) usado pelo inimigo à distância e pela
/// rajada do boss. Quem atira define a velocidade no Rigidbody2D; este script
/// causa dano no player e some ao bater no chão/parede ou depois de um tempo.
/// Precisa de um Collider2D marcado como "Is Trigger".
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class PaperProjectile : MonoBehaviour
{
    [SerializeField] private float damage = 10f;
    [SerializeField] private float lifeTime = 4f;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float spinSpeed = 360f;

    private void Awake()
    {
        if (blockingLayers.value == 0)
            blockingLayers = LayerMask.GetMask("Ground", "Wall");

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            if (other.TryGetComponent(out IDamageable target))
                target.TakeDamage(damage);

            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger && (blockingLayers.value & (1 << other.gameObject.layer)) != 0)
            Destroy(gameObject);
    }
}
