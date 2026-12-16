using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class EnemyController : MonoBehaviour, IDamageable
{
    #region Variables

    public enum EnemyState
    {
        Idle,
        Patrolling,
        Chasing,
        Attacking,
        Hurt,
        Dead
    }

    [Header("Enemy Components")]
    [SerializeField] protected Rigidbody2D body;
    [SerializeField] protected Collider2D bodyCollider;
    [SerializeField] protected Animator animator;

    [Header("Stats")]
    [SerializeField] protected float maxHealth = 30f;
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float gravity = -9.81f;

    [Header("Patrol")]
    [SerializeField] protected float patrolDistance = 3f;

    [Header("Edge Detection")]
    [SerializeField] protected bool useEdgeDetection = true;
    [SerializeField] protected float edgeCheckDistance = 1f;
    [SerializeField] protected float edgeCheckHorizontalOffset = 0.5f;
    [SerializeField] protected LayerMask groundLayer;

    [Header("Ground Check")]
    [SerializeField] protected float groundCheckDistance = 0.08f;

    [Header("Hurt")]
    [SerializeField] protected float hurtDuration = 0.4f;

    [Header("Pushable Corpse")]
    [SerializeField] protected GameObject corpsePrefab;
    [SerializeField] protected float corpseSpawnDelay = 0f;

    [Header("Audio")]
    [Tooltip("Opcional: se vazio, o som toca pelo Audio Manager.")]
    [SerializeField] protected AudioSource audioSource;
    [Tooltip("Quando vê o player e começa a perseguir.")]
    [SerializeField] protected AudioClip alertSound;
    [SerializeField] protected AudioClip hurtSound;
    [SerializeField] protected AudioClip deathSound;
    [SerializeField] protected AudioClip attackSound;

    protected const float InputDeadzone = 0.01f;
    private const float GroundSkin = 0.05f;

    public EnemyState currentState = EnemyState.Idle;

    protected float currentHealth;
    protected Transform player;
    protected Vector3 spawnPosition;

    protected bool isPlayerInDetectionRange;
    protected bool isPlayerInAttackRange;

    protected float horizontalVelocity;
    protected float verticalVelocity;
    protected float facingDirection = 1f;

    protected bool isGrounded;
    protected bool isDead;

    protected SpriteRenderer spriteRenderer;

    private ContactFilter2D groundFilter;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private LayerMask surfaceLayers;

    #endregion

    #region Unity Methods

    protected virtual void Awake()
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        currentHealth = maxHealth;
        spawnPosition = transform.position;

        if (groundLayer.value == 0)
            groundLayer = LayerMask.GetMask("Ground");

        // Gravidade calculada pelo script, como era com o CharacterController.
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;

        // Procura em Ground + Wall; o Surface decide se o topo conta como chão.
        surfaceLayers = groundLayer | LayerMask.GetMask("Wall");
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(surfaceLayers);
    }

    protected virtual void Update()
    {
        if (currentState == EnemyState.Dead)
            return;

        CheckGround();
        UpdateState();
        ApplyGravity();
        ApplyVelocity();
        UpdateAnimator();
    }

    #endregion

    #region Detecção do Player

    public virtual void SetPlayerReference(Transform playerTransform)
    {
        player = playerTransform;
        isPlayerInDetectionRange = true;
    }

    public virtual void ClearPlayerReference()
    {
        isPlayerInDetectionRange = false;
    }

    public virtual void SetPlayerInAttackRange(bool inRange)
    {
        isPlayerInAttackRange = inRange;
    }

    #endregion

    #region State Machine

    protected virtual void UpdateState()
    {
        if (currentState == EnemyState.Hurt)
            return;

        if (isPlayerInAttackRange)
        {
            ChangeState(EnemyState.Attacking);
            Attack();
            return;
        }

        if (isPlayerInDetectionRange)
        {
            ChangeState(EnemyState.Chasing);
            Chase();
            return;
        }

        ChangeState(EnemyState.Patrolling);
        Patrol();
    }

    protected virtual void ChangeState(EnemyState newState)
    {
        if (currentState == newState)
            return;

        if (newState == EnemyState.Chasing && (currentState == EnemyState.Patrolling || currentState == EnemyState.Idle))
            PlaySound(alertSound);

        currentState = newState;
    }

    protected void PlaySound(AudioClip clip, float volume = 1f)
    {
        AudioManager.PlaySFX(clip, audioSource, volume);
    }

    protected float GetDistanceToPlayer()
    {
        if (player == null)
            return Mathf.Infinity;

        return Vector2.Distance(transform.position, player.position);
    }

    #endregion

    #region Behaviors (implementados pelas subclasses)

    protected abstract void Patrol();

    protected abstract void Chase();

    protected abstract void Attack();

    #endregion

    #region Movement

    // Só define a velocidade horizontal; o ApplyVelocity aplica no Rigidbody2D.
    protected virtual void Move(float direction)
    {
        horizontalVelocity = direction * moveSpeed;

        if (Mathf.Abs(horizontalVelocity) > InputDeadzone)
            facingDirection = Mathf.Sign(horizontalVelocity);
    }

    protected virtual void ApplyVelocity()
    {
        if (body == null || !body.simulated)
            return;

        body.linearVelocity = new Vector2(horizontalVelocity, verticalVelocity);
    }

    protected virtual void CheckGround()
    {
        if (bodyCollider == null || !bodyCollider.enabled)
        {
            isGrounded = false;
            return;
        }

        Bounds bounds = bodyCollider.bounds;

        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + GroundSkin);
        Vector2 size = new Vector2(bounds.size.x * 0.9f, GroundSkin);

        int hitCount = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundFilter, groundHits, GroundSkin + groundCheckDistance);

        isGrounded = false;

        for (int i = 0; i < hitCount; i++)
        {
            if (groundHits[i].collider.attachedRigidbody == body)
                continue;

            if (!Surface.CanStandOn(groundHits[i].collider, groundLayer))
                continue;

            isGrounded = true;
            break;
        }
    }

    protected virtual bool IsEdgeAhead(float direction)
    {
        if (!useEdgeDetection || Mathf.Abs(direction) < InputDeadzone)
            return false;

        Vector2 origin = (Vector2)transform.position + new Vector2(Mathf.Sign(direction) * edgeCheckHorizontalOffset, 0f);

        RaycastHit2D ahead = Physics2D.Raycast(origin, Vector2.down, edgeCheckDistance, surfaceLayers);
        bool hasGroundAhead = ahead.collider != null && Surface.CanStandOn(ahead.collider, groundLayer);

        return !hasGroundAhead;
    }

    protected virtual void ApplyGravity()
    {
        if (isGrounded)
        {
            // Sempre empurra contra o chão: o ground check detecta o chão alguns
            // centímetros antes do contato, e com velocidade 0 o personagem ficava flutuando.
            if (verticalVelocity <= 0f)
                verticalVelocity = -2f;

            return;
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    #endregion

    #region Health

    public virtual void TakeDamage(float amount)
    {
        if (isDead)
            return;

        currentHealth -= amount;

        DamageFlash.Play(gameObject);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        PlaySound(hurtSound);

        ChangeState(EnemyState.Hurt);

        // Machucado: para no lugar enquanto o Hurt dura.
        horizontalVelocity = 0f;

        CancelInvoke(nameof(RecoverFromHurt));
        Invoke(nameof(RecoverFromHurt), hurtDuration);

        if (animator != null)
            animator.SetTrigger("Hurt");
    }

    protected virtual void RecoverFromHurt()
    {
        if (currentState == EnemyState.Hurt)
            ChangeState(EnemyState.Idle);
    }

    public virtual void Kill()
    {
        if (isDead)
            return;

        DamageFlash.Play(gameObject);
        CameraShake.Shake(0.08f, 0.12f);

        currentHealth = 0f;
        Die();
    }

    protected virtual void Die()
    {
        isDead = true;

        PlaySound(deathSound);

        // Pedaços de papelão voando.
        ParticleFX.Play(ParticleEffect.CardboardBurst, bodyCollider != null ? bodyCollider.bounds.center : transform.position);
        ChangeState(EnemyState.Dead);

        CancelInvoke();

        // Tira o corpo da física (equivale a desligar o CharacterController).
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        if (animator != null)
            animator.SetTrigger("Death");

        enabled = false;

        if (corpsePrefab != null)
        {
            if (corpseSpawnDelay > 0f)
                Invoke(nameof(SpawnCorpseAndDestroy), corpseSpawnDelay);
            else
                SpawnCorpseAndDestroy();
        }
    }

    protected virtual void SpawnCorpseAndDestroy()
    {
        Instantiate(corpsePrefab, transform.position, transform.rotation);

        Destroy(gameObject);
    }

    #endregion

    #region Animation

    protected virtual void UpdateAnimator()
    {
        // Os sprites olham para a direita: vira conforme a direção.
        if (spriteRenderer != null && currentState != EnemyState.Dead)
            spriteRenderer.flipX = facingDirection < 0f;

        if (animator == null)
            return;

        animator.SetFloat("Speed", Mathf.Abs(horizontalVelocity));
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetBool("IsChasing", currentState == EnemyState.Chasing);
    }

    #endregion

    #region Debug

    protected virtual void OnDrawGizmosSelected()
    {
        if (!useEdgeDetection)
            return;

        Vector3 origin = transform.position + new Vector3(facingDirection * edgeCheckHorizontalOffset, 0f, 0f);

        Gizmos.color = IsEdgeAhead(facingDirection) ? Color.red : Color.green;
        Gizmos.DrawLine(origin, origin + Vector3.down * edgeCheckDistance);
    }

    #endregion
}
