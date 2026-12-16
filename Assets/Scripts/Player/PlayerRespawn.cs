using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Traz o player de volta no último checkpoint quando ele morre, e teleporta
/// o player de volta pra uma borda segura quando ele cai num FallZone.
/// Coloque no mesmo GameObject do player (junto do PlayerHealth).
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Respawn")]
    [SerializeField] private Transform initialSpawnPoint;
    [SerializeField] private float respawnDelay = 1f;

    private PlayerHealth playerHealth;
    private PlayerCharacterController controller;
    private Rigidbody2D body;

    private Vector3 checkpointPosition;
    private bool isRespawning;

    public event Action OnRespawned;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        controller = GetComponent<PlayerCharacterController>();
        body = GetComponent<Rigidbody2D>();

        checkpointPosition = initialSpawnPoint != null ? initialSpawnPoint.position : transform.position;
    }

    private void OnEnable()
    {
        playerHealth.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        playerHealth.OnDeath -= HandleDeath;
    }

    public void SetCheckpoint(Vector3 position)
    {
        checkpointPosition = position;
    }

    // Com Rigidbody2D, a posição precisa ser trocada no corpo também, senão a
    // física devolve o player para onde estava no próximo passo.
    public void TeleportTo(Vector3 position)
    {
        if (body != null)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }

        transform.position = position;

        if (controller != null)
            controller.ResetMotion();
    }

    private void HandleDeath()
    {
        if (!isRespawning)
            StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;

        // Desliga o controle enquanto a animação de morte toca.
        if (controller != null)
            controller.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        TeleportTo(checkpointPosition);

        playerHealth.Revive();

        if (controller != null)
            controller.enabled = true;

        isRespawning = false;

        OnRespawned?.Invoke();
    }
}
