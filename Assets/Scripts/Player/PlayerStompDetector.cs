using UnityEngine;

/// <summary>
/// Coloque este script num GameObject filho posicionado nos pés do player,
/// com um Collider2D pequeno marcado como "Is Trigger" (cobrindo só a base dos pés).
/// Quando esse trigger encosta num inimigo, ele é morto instantaneamente e o
/// player recebe um pequeno impulso para cima (igual ao clássico "pulo na cabeça").
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlayerStompDetector : MonoBehaviour
{
    [Header("Stomp")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private PlayerCharacterController playerController;
    // Quão abaixo do topo do inimigo os pés ainda contam como "pisar na cabeça".
    // Evita que encostar de lado num inimigo grande (o boss) conte como stomp.
    [SerializeField] private float topTolerance = 0.3f;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponentInParent<PlayerCharacterController>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(enemyTag))
            return;

        if (!other.TryGetComponent(out EnemyController enemy))
            return;

        if (transform.position.y < other.bounds.max.y - topTolerance)
            return;

        // No boss, Kill() só causa dano se a cabeça estiver vulnerável;
        // o bounce acontece de qualquer jeito.
        enemy.Kill();

        if (playerController != null)
            playerController.PerformStompBounce();
    }
}
