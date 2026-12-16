using System.Collections;
using UnityEngine;

/// <summary>
/// Plataforma de mão única: o player atravessa pulando por baixo e pousa em cima.
/// Segurando para baixo + pulo, ele desce através dela.
///
/// Basta colocar este script numa plataforma com um Collider2D (não trigger):
/// ele configura sozinho o PlatformEffector2D. O PlayerCharacterController usa
/// CanStandOn() para não "pousar" enquanto ainda está atravessando a plataforma.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class OneWayPlatform : MonoBehaviour
{
    [Header("One Way")]
    [Tooltip("Abertura (em graus) da face de cima que segura o player.")]
    [SerializeField] private float surfaceArc = 160f;

    [Tooltip("Quanto os pés podem estar abaixo do topo e ainda contar como pousado.")]
    [SerializeField] private float landingTolerance = 0.1f;

    [Header("Drop Through")]
    [Tooltip("Tempo que a plataforma ignora o player depois de descer por ela.")]
    [SerializeField] private float dropThroughTime = 0.35f;

    private Collider2D platformCollider;
    private Collider2D droppingCollider;

    public float Top => platformCollider.bounds.max.y;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        platformCollider.usedByEffector = true;

        if (!TryGetComponent(out PlatformEffector2D effector))
            effector = gameObject.AddComponent<PlatformEffector2D>();

        effector.useOneWay = true;
        effector.useOneWayGrouping = true;
        effector.surfaceArc = surfaceArc;
    }

    // Só conta como chão se os pés estão no topo (não no meio da plataforma)
    // e se este collider não está descendo através dela agora.
    public bool CanStandOn(Collider2D other)
    {
        if (other == droppingCollider)
            return false;

        return other.bounds.min.y >= Top - landingTolerance;
    }

    // O player está descendo através desta plataforma agora (não deve ser "puxado" para cima).
    public bool IsDropping(Collider2D other) => other != null && other == droppingCollider;

    public void DropThrough(Collider2D other)
    {
        if (other == null || droppingCollider == other)
            return;

        StartCoroutine(DropRoutine(other));
    }

    private IEnumerator DropRoutine(Collider2D other)
    {
        droppingCollider = other;
        Physics2D.IgnoreCollision(platformCollider, other, true);

        yield return new WaitForSeconds(dropThroughTime);

        if (other != null)
            Physics2D.IgnoreCollision(platformCollider, other, false);

        droppingCollider = null;
    }
}
