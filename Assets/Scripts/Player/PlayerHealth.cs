using System;
using UnityEngine;

/// <summary>
/// Sistema de vida do player. Recebe dano de inimigos (via IDamageable), pode
/// se curar coletando itens (HealthPickup chama Heal diretamente) e tem um
/// período de invencibilidade logo após tomar dano, pra evitar perder a vida
/// toda de uma vez encostando várias vezes seguidas no mesmo inimigo.
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    #region Variables

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Invulnerability")]
    [SerializeField] private float invulnerabilityDuration = 1f;

    [Header("Components")]
    [SerializeField] private Animator animator;

    [Header("Audio")]
    [Tooltip("Opcional: se vazio, o som toca pelo Audio Manager.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private AudioClip healSound;
    [SerializeField] private AudioClip respawnSound;

    private bool isInvulnerable;
    private bool isDead;

    public event Action<float, float> OnHealthChanged; // (vidaAtual, vidaMaxima)
    public event Action OnDeath;
    public event Action OnRevived;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;

    #endregion

    #region Unity Methods

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        currentHealth = maxHealth;
    }

    #endregion

    #region Damage

    public void TakeDamage(float amount)
    {
        if (isDead || isInvulnerable)
            return;

        currentHealth = Mathf.Max(currentHealth - amount, 0f);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        // Game feel: pisca branco e treme a câmera.
        DamageFlash.Play(gameObject);
        CameraShake.Shake(0.22f, 0.22f);

        if (currentHealth <= 0f)
        {
            AudioManager.PlaySFX(deathSound, audioSource);
            Die();
            return;
        }

        AudioManager.PlaySFX(hurtSound, audioSource);

        StartInvulnerability();

        if (animator != null)
            animator.SetTrigger("Hurt");
    }

    private void StartInvulnerability()
    {
        isInvulnerable = true;

        CancelInvoke(nameof(EndInvulnerability));
        Invoke(nameof(EndInvulnerability), invulnerabilityDuration);
    }

    private void EndInvulnerability()
    {
        isInvulnerable = false;
    }

    #endregion

    #region Heal

    public void Heal(float amount)
    {
        if (isDead)
            return;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        AudioManager.PlaySFX(healSound, audioSource);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void IncreaseHealth(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        AudioManager.PlaySFX(healSound, audioSource);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    #endregion

    #region Death

    private void Die()
    {
        isDead = true;

        CancelInvoke();

        if (animator != null)
            animator.SetTrigger("Death");

        // O PlayerRespawn escuta esse evento, desliga o controle e
        // traz o player de volta no último checkpoint.
        OnDeath?.Invoke();
    }

    // Chamado pelo PlayerRespawn: volta com a vida cheia.
    public void Revive()
    {
        isDead = false;
        isInvulnerable = false;

        CancelInvoke();

        currentHealth = maxHealth;

        if (animator != null)
            animator.SetTrigger("Respawn");

        AudioManager.PlaySFX(respawnSound, audioSource);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnRevived?.Invoke();
    }

    #endregion
}
