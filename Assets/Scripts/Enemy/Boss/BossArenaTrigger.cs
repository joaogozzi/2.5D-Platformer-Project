using UnityEngine;

/// <summary>
/// Começa a luta quando o player entra na arena e fecha a porta atrás dele.
/// Se o player morrer, reinicia o boss e reabre a porta (o player volta no
/// checkpoint do lado de fora e precisa entrar de novo).
///
/// Coloque num GameObject com um Collider2D marcado como "Is Trigger", logo
/// DEPOIS da porta, dentro da arena, para o respawn não reiniciar a luta sozinho.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BossArenaTrigger : MonoBehaviour
{
    [SerializeField] private WardenBoss boss;
    [SerializeField] private GameObject entranceBlocker;
    [SerializeField] private string playerTag = "Player";

    [Header("Music")]
    [Tooltip("Toca quando a luta começa.")]
    [SerializeField] private AudioClip bossMusic;
    [Tooltip("Toca quando o boss é derrotado (vazio = para a música).")]
    [SerializeField] private AudioClip victoryMusic;
    [SerializeField] private AudioClip doorCloseSound;

    private bool fightActive;
    private PlayerHealth trackedPlayer;

    private void Awake()
    {
        if (entranceBlocker != null)
            entranceBlocker.SetActive(false);
    }

    private void OnEnable()
    {
        if (boss != null)
            boss.OnDefeated += HandleBossDefeated;
    }

    private void OnDisable()
    {
        if (boss != null)
            boss.OnDefeated -= HandleBossDefeated;

        StopTrackingPlayer();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (fightActive || boss == null || !other.CompareTag(playerTag))
            return;

        if (!other.TryGetComponent(out PlayerHealth playerHealth) || playerHealth.IsDead)
            return;

        fightActive = true;

        trackedPlayer = playerHealth;
        trackedPlayer.OnDeath += HandlePlayerDeath;

        if (entranceBlocker != null)
            entranceBlocker.SetActive(true);

        AudioManager.PlaySFX(doorCloseSound);

        if (bossMusic != null)
            AudioManager.PlayMusic(bossMusic, 0.5f);

        boss.StartFight();
    }

    private void HandlePlayerDeath()
    {
        StopTrackingPlayer();

        boss.ResetFight();

        if (entranceBlocker != null)
            entranceBlocker.SetActive(false);

        // Volta para a música da fase.
        AudioManager.RestoreSceneMusic();

        fightActive = false;
    }

    private void HandleBossDefeated()
    {
        StopTrackingPlayer();

        if (victoryMusic != null)
            AudioManager.PlayMusic(victoryMusic, 0.3f);
        else
            AudioManager.StopMusic(1.5f);
    }

    private void StopTrackingPlayer()
    {
        if (trackedPlayer != null)
            trackedPlayer.OnDeath -= HandlePlayerDeath;

        trackedPlayer = null;
    }
}
