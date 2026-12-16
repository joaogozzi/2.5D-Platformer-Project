using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerCharacterController : MonoBehaviour
{
    #region Variables

    public enum PlayerState
    {
        Idle,
        Moving,
        Jumping,
        Attacking,
        Dashing,
        Gliding
    }

    [Header("Player Components")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Collider2D bodyCollider;
    [SerializeField] private Animator animator;

    [Header("Stats Config")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Ground Check")]
    // Layers em que o player pode pisar (chão, plataformas, caixas-corpo).
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDistance = 0.08f;

    [Header("Abilities")]
    [SerializeField] private PlayerAbilities abilities;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashTime = 0.25f;
    [SerializeField] private float dashCooldown = 2f;
    // Libera o dash de novo ao tocar o chão (com um cooldown mínimo), pra
    // permitir vários vãos de dash seguidos sem esperar o dashCooldown inteiro.
    [SerializeField] private bool resetDashOnLanding = true;
    [SerializeField] private float dashGroundCooldown = 0.3f;

    [Header("Wall Movement")]
    [SerializeField] private float wallSlidingSpeed = 2f;
    [SerializeField] private float wallJumpingPowerX = 8f;
    [SerializeField] private float wallJumpingPowerY = 10f;
    [SerializeField] private float wallJumpingTime = 0.2f;
    [SerializeField] private float wallCheckDistance = 0.8f;
    [SerializeField] private LayerMask wallLayer;

    [Header("Stomp")]
    [SerializeField] private float stompBounceHeight = 3f;

    [Header("Ledge Assist")]
    [Tooltip("Se no topo do pulo os pés ficarem até esta distância ABAIXO do topo de uma plataforma de mão única, o player sobe nela (evita atravessar e cair de volta).")]
    [SerializeField] private float ledgeAssistHeight = 0.45f;
    [Tooltip("Quanto do corpo (largura) precisa estar em cima da plataforma para o assist funcionar.")]
    [SerializeField] private float ledgeAssistMinOverlap = 0.2f;

    [Header("Push")]
    [SerializeField] private float pushPower = 2f;

    [Header("Damage Feedback")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float knockbackHeight = 3f;
    [SerializeField] private float knockbackDuration = 0.2f;

    [Header("Audio")]
    [Tooltip("Opcional: se vazio, o som toca pelo Audio Manager.")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] footstepSounds;
    [SerializeField] private float footstepInterval = 0.3f;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip doubleJumpSound;
    [SerializeField] private AudioClip wallJumpSound;
    [SerializeField] private AudioClip landSound;
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip stompSound;
    [Tooltip("Som em loop enquanto desliza na parede.")]
    [SerializeField] private AudioClip wallSlideLoop;
    [Tooltip("Som em loop enquanto empurra uma caixa.")]
    [SerializeField] private AudioClip pushLoop;

    // Tolerância para tratar valores próximos de zero como "sem input"/"parado".
    private const float InputDeadzone = 0.01f;

    // Espessura da caixa usada na checagem de chão.
    private const float GroundSkin = 0.05f;

    public PlayerState currentState = PlayerState.Idle;

    // Input
    private Vector2 moveInput;

    // Movement
    private float horizontalVelocity;
    private float verticalVelocity;

    // Ground
    private bool isGrounded;
    private ContactFilter2D groundFilter;
    private OneWayPlatform currentPlatform;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private readonly RaycastHit2D[] wallHits = new RaycastHit2D[8];
    private readonly Collider2D[] ledgeHits = new Collider2D[8];
    private LayerMask surfaceLayers;

    // Direction
    private float facingDirection = 1f;

    // Jump
    private bool canDoubleJump;

    // Wall movement
    private bool isWallSliding;

    // Partículas (pouso, wall slide, rastro do dash).
    private bool fxWasGrounded = true;
    private float fxAirTime;
    private float fxFallSpeed;
    private float fxWallDustTimer;

    // Áudio
    private float footstepTimer;
    private AudioSource wallSlideSource;
    private AudioSource pushSource;
    private bool isWallJumping;
    private float wallJumpingDirection;
    private float wallJumpingCounter;

    // Dash
    private bool canDash = true;
    private float dashDirection;
    private float lastDashEndTime = -100f;

    // Damage feedback
    private float lastKnownHealth;
    private bool isKnockedBack;

    // Animator
    private int currentAnimationDirection;
    private SpriteRenderer spriteRenderer;
    private float colliderOffsetX;
    private float pushAnimTimer;

    #endregion

    #region Unity Methods

    private void Awake()
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // O sprite é desenhado olhando para a direita; o flipX e o offset do
        // collider acompanham a direção (ver UpdateSpriteFacing).
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (bodyCollider != null)
            colliderOffsetX = Mathf.Abs(bodyCollider.offset.x);

        if (wallLayer.value == 0)
            wallLayer = LayerMask.GetMask("Wall");

        if (groundLayer.value == 0)
            groundLayer = LayerMask.GetMask("Ground", "Wall");

        if (groundLayer.value == 0)
            Debug.LogWarning($"{name}: 'Ground Layer' não está configurada e não existem as layers 'Ground'/'Wall'. O player nunca vai detectar o chão.", this);

        if (abilities == null)
            abilities = GetComponent<PlayerAbilities>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        SetupBody();

        // Checagem de chão ignora triggers (pickups, zonas de detecção etc.).
        // O cast procura em Ground + Wall; quem decide se o topo conta como chão
        // é o Surface.CanStandOn (layer por padrão, ou o componente Surface).
        surfaceLayers = groundLayer | wallLayer;
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(surfaceLayers);
    }

    private void Start()
    {
        if (playerHealth != null)
        {
            lastKnownHealth = playerHealth.CurrentHealth;
            playerHealth.OnHealthChanged += HandleHealthChanged;
        }

        if (InputManager.Instance == null)
            return;

        InputManager.Instance.OnPlayerMove += HandleMovement;
        InputManager.Instance.OnJump += HandleJump;
        InputManager.Instance.OnDash += HandleDash;

        // InputManager.Instance.OnAttack += HandleAttack;
    }

    private void Update()
    {
        CheckGround();
        TryLedgeAssist();

        UpdateState();

        UpdateWallMovement();

        if (currentState != PlayerState.Dashing)
            ApplyGravity();

        if (currentState != PlayerState.Attacking)
            ApplyMovement();
        else
            body.linearVelocity = new Vector2(0f, verticalVelocity);

        UpdateAnimator();
    }

    // Desligado (ex: morto, esperando respawn): o corpo não pode continuar
    // deslizando com a última velocidade aplicada.
    private void OnDisable()
    {
        if (body != null)
            body.linearVelocity = Vector2.zero;

        StopLoops();
    }

    #endregion

    #region Physics Setup

    // A gravidade é calculada pelo próprio script (mesma matemática de pulo do
    // CharacterController), então a gravidade da física 2D fica desligada.
    private void SetupBody()
    {
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // Sem isso o player "dorme" parado e o OnTriggerStay2D dos espinhos para de rodar.
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;

        // Sem atrito, o player não gruda nas paredes ao pressionar contra elas.
        if (bodyCollider.sharedMaterial == null)
            bodyCollider.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
    }

    #endregion

    #region Ground Check

    private void CheckGround()
    {
        Bounds bounds = bodyCollider.bounds;

        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + GroundSkin);
        Vector2 size = new Vector2(bounds.size.x * 0.9f, GroundSkin);

        int hitCount = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundFilter, groundHits, GroundSkin + groundCheckDistance);

        bool touchingGround = false;
        currentPlatform = null;

        for (int i = 0; i < hitCount; i++)
        {
            // Ignora os próprios colliders do player.
            if (groundHits[i].collider.attachedRigidbody == body)
                continue;

            // Parede com topo liberado conta como chão; chão marcado "No" não conta.
            if (!Surface.CanStandOn(groundHits[i].collider, groundLayer))
                continue;

            // Plataforma de mão única: só é chão quando os pés estão em cima dela,
            // não enquanto o player ainda está atravessando por baixo.
            if (groundHits[i].collider.TryGetComponent(out OneWayPlatform platform))
            {
                if (!platform.CanStandOn(bodyCollider))
                    continue;

                currentPlatform = platform;
            }

            touchingGround = true;
            break;
        }

        // Subindo (logo depois de um pulo) não conta como chão.
        isGrounded = touchingGround && verticalVelocity <= 0.01f;

        UpdateLandingEffect();
        UpdateMovementSounds();
    }

    #endregion

    #region Player State

    private void UpdateState()
    {
        if (currentState == PlayerState.Dashing)
            return;

        if (currentState == PlayerState.Attacking)
            return;

        if (currentState == PlayerState.Gliding)
        {
            UpdateGlidingState();
            return;
        }

        if (isGrounded)
        {
            if (Mathf.Abs(horizontalVelocity) > InputDeadzone)
                ChangeState(PlayerState.Moving);
            else
                ChangeState(PlayerState.Idle);

            return;
        }

        ChangeState(PlayerState.Jumping);
    }

    private void ChangeState(PlayerState newState)
    {
        if (currentState == newState)
            return;

        // Lógica ao entrar no novo estado.
        if (newState == PlayerState.Attacking)
            horizontalVelocity = 0f;

        currentState = newState;
    }

    // Pulo que quase alcança uma plataforma de mão única: no topo do pulo (ou já caindo)
    // os pés ficam um pouco abaixo do topo dela, o efetor não segura e o player cairia
    // de volta atravessando. Aqui o player é colocado em cima da plataforma.
    private void TryLedgeAssist()
    {
        if (isGrounded || bodyCollider == null || ledgeAssistHeight <= 0f)
            return;

        // Só perto do topo do pulo ou caindo (subindo rápido ele ainda vai passar sozinho).
        if (verticalVelocity > 1.5f || currentState == PlayerState.Dashing)
            return;

        Bounds bounds = bodyCollider.bounds;
        Vector2 center = new Vector2(bounds.center.x, bounds.min.y + ledgeAssistHeight * 0.5f);
        Vector2 size = new Vector2(bounds.size.x * 0.9f, ledgeAssistHeight);

        int count = Physics2D.OverlapBox(center, size, 0f, groundFilter, ledgeHits);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = ledgeHits[i];

            if (hit == null || hit.attachedRigidbody == body)
                continue;

            if (!hit.TryGetComponent(out OneWayPlatform platform) || platform.IsDropping(bodyCollider))
                continue;

            float top = platform.Top;
            float feet = bounds.min.y;

            if (feet >= top || top - feet > ledgeAssistHeight)
                continue;

            float overlap = Mathf.Min(bounds.max.x, hit.bounds.max.x) - Mathf.Max(bounds.min.x, hit.bounds.min.x);

            if (overlap < ledgeAssistMinOverlap)
                continue;

            // Sobe o player até o topo da plataforma e pousa.
            Vector3 lift = Vector3.up * (top - feet + 0.02f);
            transform.position += lift;
            body.position = transform.position;

            verticalVelocity = 0f;
            isGrounded = true;
            currentPlatform = platform;
            return;
        }
    }

    // Poeira ao pousar: maior quanto mais rápido o player caiu.
    private void UpdateLandingEffect()
    {
        if (!isGrounded)
        {
            fxAirTime += Time.deltaTime;
            fxFallSpeed = Mathf.Min(fxFallSpeed, verticalVelocity);
        }
        else
        {
            if (!fxWasGrounded && fxAirTime > 0.15f)
            {
                ParticleFX.Play(ParticleEffect.LandDust, FeetPosition, Mathf.Clamp(-fxFallSpeed / 10f, 0.85f, 1.4f));
                PlaySound(landSound, Mathf.Clamp(-fxFallSpeed / 15f, 0.4f, 1f));
            }

            fxAirTime = 0f;
            fxFallSpeed = 0f;
        }

        fxWasGrounded = isGrounded;
    }

    // Passos enquanto anda no chão + loops de wall slide e empurrar.
    private void UpdateMovementSounds()
    {
        bool walking = isGrounded && currentState != PlayerState.Dashing && Mathf.Abs(horizontalVelocity) > 0.5f;

        if (walking)
        {
            footstepTimer -= Time.deltaTime;

            if (footstepTimer <= 0f)
            {
                footstepTimer = footstepInterval;

                if (footstepSounds != null && footstepSounds.Length > 0)
                    PlaySound(footstepSounds[Random.Range(0, footstepSounds.Length)], 0.6f, 0.1f);
            }
        }
        else
        {
            // O primeiro passo sai logo que começa a andar.
            footstepTimer = 0.05f;
        }

        UpdateLoop(ref wallSlideSource, wallSlideLoop, isWallSliding);
        UpdateLoop(ref pushSource, pushLoop, pushAnimTimer > 0f && isGrounded);
    }

    private static void UpdateLoop(ref AudioSource loop, AudioClip clip, bool shouldPlay)
    {
        if (shouldPlay && loop == null && clip != null)
        {
            loop = AudioManager.StartLoop(clip, 0.7f);
        }
        else if (!shouldPlay && loop != null)
        {
            AudioManager.StopLoop(loop);
            loop = null;
        }
    }

    private void StopLoops()
    {
        AudioManager.StopLoop(wallSlideSource);
        AudioManager.StopLoop(pushSource);
        wallSlideSource = null;
        pushSource = null;
    }

    private void PlaySound(AudioClip clip, float volume = 1f, float pitchVariation = 0.05f)
    {
        AudioManager.PlaySFX(clip, audioSource, volume, pitchVariation);
    }

    private Vector3 FeetPosition
    {
        get
        {
            if (bodyCollider == null)
                return transform.position;

            Bounds bounds = bodyCollider.bounds;
            return new Vector3(bounds.center.x, bounds.min.y, 0f);
        }
    }

    private Vector3 BodyCenter => bodyCollider != null ? bodyCollider.bounds.center : transform.position;

    #endregion

    #region Input

    private void HandleMovement(Vector2 inputDirection)
    {
        // Apenas guarda o input.
        moveInput = inputDirection;

        float inputX = Mathf.Clamp(inputDirection.x, -1f, 1f);

        if (Mathf.Abs(inputX) > InputDeadzone)
            facingDirection = Mathf.Sign(inputX);
    }

    private void HandleJump()
    {
        // Ignora input enquanto o controller está desligado (ex: morto, esperando respawn).
        if (!enabled)
            return;

        // Wall Jump (isWallSliding só fica true se o wall jump estiver desbloqueado)
        if (isWallSliding)
        {
            PerformWallJump();
            return;
        }

        // Baixo + pulo em cima de uma plataforma de mão única: desce através dela.
        if (isGrounded && currentPlatform != null && moveInput.y < -0.5f)
        {
            currentPlatform.DropThrough(bodyCollider);
            isGrounded = false;
            return;
        }

        // Normal Jump
        if (isGrounded)
        {
            ParticleFX.Play(ParticleEffect.JumpDust, FeetPosition);
            PlaySound(jumpSound);
            PerformJump();
            return;
        }

        // Double Jump
        if (canDoubleJump && HasAbility(PlayerAbility.DoubleJump))
        {
            PerformJump();
            canDoubleJump = false;

            ParticleFX.Play(ParticleEffect.DoubleJump, FeetPosition);
            PlaySound(doubleJumpSound);

            // O pulo duplo tem animação própria (cambalhota).
            if (animator != null)
            {
                animator.ResetTrigger("Jump");
                animator.SetTrigger("DoubleJump");
            }
        }
    }

    #endregion

    #region Movement

    private void ApplyMovement()
    {
        if (currentState != PlayerState.Dashing && !isWallJumping && !isKnockedBack)
            horizontalVelocity = moveInput.x * moveSpeed;

        // O Rigidbody2D move o player e resolve as colisões no próximo passo da física.
        body.linearVelocity = new Vector2(horizontalVelocity, verticalVelocity);

        UpdateFacingDirection();
    }

    private void UpdateFacingDirection()
    {
        bool isMoving = Mathf.Abs(horizontalVelocity) > InputDeadzone;

        if (isMoving)
            facingDirection = Mathf.Sign(horizontalVelocity);

        FlipAnimation(facingDirection, isMoving);
    }

    #endregion

    #region Gravity

    private void ApplyGravity()
    {
        if (isGrounded)
        {
            canDoubleJump = true;

            if (resetDashOnLanding && !canDash && Time.time - lastDashEndTime >= dashGroundCooldown)
                canDash = true;

            // Sempre empurra contra o chão: o ground check detecta o chão alguns
            // centímetros antes do contato, e com velocidade 0 o personagem ficava flutuando.
            if (verticalVelocity <= 0f)
                verticalVelocity = -2f;

            return;
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    #endregion

    #region Jump

    private void PerformJump()
    {
        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        // Já está saindo do chão: evita que a checagem deste frame o "cole" de volta.
        isGrounded = false;

        isWallJumping = false;

        if (animator != null)
            animator.SetTrigger("Jump");
    }

    private void PerformWallJump()
    {
        if (wallJumpingCounter <= 0f)
            return;

        isWallJumping = true;

        // Empurra o personagem para longe da parede.
        horizontalVelocity = -wallJumpingDirection * wallJumpingPowerX;

        verticalVelocity = wallJumpingPowerY;

        ParticleFX.Play(ParticleEffect.JumpDust, BodyCenter + new Vector3(wallJumpingDirection * 0.3f, -0.3f, 0f), 0.8f);
        PlaySound(wallJumpSound != null ? wallJumpSound : jumpSound);

        wallJumpingCounter = 0f;

        facingDirection = Mathf.Sign(horizontalVelocity);

        // Mantém isWallJumping = true por um tempo, para que o ApplyMovement
        // não sobrescreva a velocidade horizontal enquanto o player está
        // sendo empurrado para longe da parede.
        CancelInvoke(nameof(StopWallJumping));
        Invoke(nameof(StopWallJumping), wallJumpingTime);

        if (animator != null)
            animator.SetTrigger("Jump");
    }

    #endregion

    #region Wall Movement

    private void UpdateWallMovement()
    {
        if (isWallJumping)
        {
            if (verticalVelocity <= 0f)
                StopWallJumping();
        }

        WallSlide();
        WallJump();
    }

    private bool IsWalled(out float wallDirection)
    {
        // Parede à direita
        if (HasWallJumpSurface(Vector2.right))
        {
            wallDirection = 1f;
            return true;
        }

        // Parede à esquerda
        if (HasWallJumpSurface(Vector2.left))
        {
            wallDirection = -1f;
            return true;
        }

        wallDirection = 0f;
        return false;
    }

    // Procura em Ground + Wall e deixa o Surface decidir se a lateral aceita wall jump.
    private bool HasWallJumpSurface(Vector2 direction)
    {
        int count = Physics2D.Raycast(transform.position, direction, groundFilter, wallHits, wallCheckDistance);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = wallHits[i].collider;

            if (hit.isTrigger || hit.attachedRigidbody == body)
                continue;

            // O primeiro collider sólido na frente é a parede: ou aceita wall jump, ou não.
            return Surface.CanWallJump(hit, wallLayer);
        }

        return false;
    }

    private void WallSlide()
    {
        float wallDirection;

        bool touchingWall = IsWalled(out wallDirection);

        if (touchingWall && HasAbility(PlayerAbility.WallJump) && !isGrounded && Mathf.Abs(moveInput.x) > InputDeadzone && !isWallJumping)
        {
            isWallSliding = true;

            wallJumpingDirection = wallDirection;

            verticalVelocity = Mathf.Max(verticalVelocity, -wallSlidingSpeed);

            wallJumpingCounter = wallJumpingTime;

            // Poeirinha raspando na parede.
            fxWallDustTimer -= Time.deltaTime;

            if (fxWallDustTimer <= 0f && bodyCollider != null)
            {
                fxWallDustTimer = 0.09f;
                Bounds bounds = bodyCollider.bounds;
                ParticleFX.Play(ParticleEffect.WallSlideDust, new Vector3(bounds.center.x + wallDirection * bounds.extents.x, bounds.min.y + 0.35f, 0f));
            }
        }
        else
        {
            isWallSliding = false;
        }
    }

    private void WallJump()
    {
        if (isWallSliding)
        {
            wallJumpingCounter = wallJumpingTime;
        }
        else
        {
            wallJumpingCounter -= Time.deltaTime;

            if (wallJumpingCounter < 0f)
                wallJumpingCounter = 0f;
        }
    }

    private void StopWallJumping()
    {
        isWallJumping = false;
    }

    #endregion

    #region Dash

    private void HandleDash()
    {
        if (!enabled || !canDash)
            return;

        if (!HasAbility(PlayerAbility.Dash))
            return;

        if (currentState == PlayerState.Attacking)
            return;

        StartCoroutine(PerformDash());
    }

    private IEnumerator PerformDash()
    {
        ChangeState(PlayerState.Dashing);

        canDash = false;

        // Usa a direção que o personagem está olhando.
        dashDirection = facingDirection;

        horizontalVelocity = dashDirection * dashSpeed;

        // Cancela a velocidade vertical durante o dash.
        verticalVelocity = 0f;

        ParticleFX.Play(ParticleEffect.DashBurst, BodyCenter, 1f, dashDirection);
        PlaySound(dashSound);

        float elapsedTime = 0f;
        float trailTimer = 0f;

        // O ApplyMovement aplica horizontalVelocity no Rigidbody2D a cada frame;
        // aqui só seguramos o estado de dash pelo tempo do dash.
        while (elapsedTime < dashTime)
        {
            verticalVelocity = 0f;
            elapsedTime += Time.deltaTime;

            // Rastro de linhas de velocidade.
            trailTimer -= Time.deltaTime;

            if (trailTimer <= 0f)
            {
                trailTimer = 0.04f;
                ParticleFX.Play(ParticleEffect.DashTrail, BodyCenter, 1f, dashDirection);
            }

            yield return null;
        }

        horizontalVelocity = dashDirection * moveSpeed;

        ChangeState(PlayerState.Idle);

        lastDashEndTime = Time.time;

        yield return new WaitForSeconds(dashCooldown);

        canDash = true;
    }

    #endregion

    #region Glide

    private void UpdateGlidingState()
    {
        // Implementar Glide futuramente.

        // Exemplo:
        //
        // verticalVelocity = -glideFallSpeed;
        //
        // if (isGrounded)
        // {
        //     ChangeState(PlayerState.Idle);
        // }
    }

    #endregion

    #region Attack

    private void HandleAttack()
    {
        if (currentState == PlayerState.Attacking)
            return;

        if (currentState == PlayerState.Dashing)
            return;

        ChangeState(PlayerState.Attacking);

        if (animator != null)
            animator.SetTrigger("Attack");
    }

    #endregion

    #region Collisions (Push and Ceiling)

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleCollision(collision);
    }

    private void HandleCollision(Collision2D collision)
    {
        // Plataformas de mão única nunca funcionam como teto: o player tem
        // que atravessá-las por baixo.
        bool isOneWay = collision.collider.GetComponent<OneWayPlatform>() != null;

        for (int i = 0; !isOneWay && i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);

            // Contatos desligados pelo PlatformEffector2D não contam.
            if (!contact.enabled)
                continue;

            Vector2 normal = contact.normal;

            // Bateu a cabeça no teto: para de subir na hora, em vez de
            // continuar "empurrando" o teto até a gravidade vencer.
            if (normal.y < -0.5f && verticalVelocity > 0f)
                verticalVelocity = 0f;
        }

        TryPush(collision);
    }

    // Empurra objetos com Rigidbody2D dinâmico (ex: o "corpo caixa" de um
    // inimigo morto) na direção em que o player está andando.
    private void TryPush(Collision2D collision)
    {
        Rigidbody2D hitBody = collision.rigidbody;

        if (hitBody == null || hitBody.bodyType != RigidbodyType2D.Dynamic)
            return;

        if (Mathf.Abs(horizontalVelocity) <= InputDeadzone)
            return;

        float pushDirection = Mathf.Sign(horizontalVelocity);

        // Só empurra o que está do lado para onde o player anda (ignora
        // contatos vindos de cima/baixo, como pisar em cima da caixa).
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;

            if (Mathf.Abs(normal.x) > 0.5f && Mathf.Sign(-normal.x) == pushDirection)
            {
                // Mantém a animação de empurrar ligada enquanto houver contato.
                pushAnimTimer = 0.15f;

                hitBody.linearVelocity = new Vector2(pushDirection * pushPower, hitBody.linearVelocity.y);
                return;
            }
        }
    }

    #endregion

    #region Stomp

    // Chamado pelo PlayerStompDetector (trigger nos pés do player) quando ele
    // pisa na cabeça de um inimigo e o mata.
    public void PerformStompBounce()
    {
        verticalVelocity = Mathf.Sqrt(stompBounceHeight * -2f * gravity);
        isGrounded = false;

        // Permite emendar outro pulo logo após o stomp.
        canDoubleJump = true;

        PlaySound(stompSound);

        if (animator != null)
            animator.SetTrigger("Jump");
    }

    #endregion

    #region Abilities

    // Sem um PlayerAbilities no player, tudo fica liberado (útil em cenas de teste).
    private bool HasAbility(PlayerAbility ability)
    {
        return abilities == null || abilities.Has(ability);
    }

    #endregion

    #region Damage Feedback

    // Inscrito no PlayerHealth.OnHealthChanged: só reage quando a vida diminuiu
    // (cura e revive também disparam o evento).
    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        if (currentHealth < lastKnownHealth && currentHealth > 0f)
            ApplyKnockback(-facingDirection);

        lastKnownHealth = currentHealth;
    }

    // Empurra o player na direção informada com um pequeno pulo. Público para
    // que outros sistemas (ex: o boss) possam aplicar knockback também.
    public void ApplyKnockback(float horizontalDirection)
    {
        float direction = Mathf.Abs(horizontalDirection) > InputDeadzone ? Mathf.Sign(horizontalDirection) : -facingDirection;

        horizontalVelocity = direction * knockbackForce;
        verticalVelocity = Mathf.Sqrt(knockbackHeight * -2f * gravity);
        isGrounded = false;

        isKnockedBack = true;
        CancelInvoke(nameof(EndKnockback));
        Invoke(nameof(EndKnockback), knockbackDuration);
    }

    private void EndKnockback()
    {
        isKnockedBack = false;
    }

    // Zera toda a movimentação. Usado pelo PlayerRespawn ao teleportar o player.
    public void ResetMotion()
    {
        StopAllCoroutines();
        CancelInvoke();

        horizontalVelocity = 0f;
        verticalVelocity = 0f;

        if (body != null)
            body.linearVelocity = Vector2.zero;

        isKnockedBack = false;
        isWallJumping = false;
        isWallSliding = false;
        canDash = true;

        ChangeState(PlayerState.Idle);
    }

    #endregion

    #region Animation

    private void FlipAnimation(float direction, bool isMoving)
    {
        if (animator == null)
            return;

        if (!isMoving)
        {
            // Stopped
            if (currentAnimationDirection != 0)
            {
                animator.SetInteger("Side", 0);
                currentAnimationDirection = 0;
            }

            return;
        }

        if (direction > 0f)
        {
            // Going Right
            if (currentAnimationDirection != 1)
            {
                animator.SetInteger("Side", 1);
                currentAnimationDirection = 1;
            }
        }
        else if (direction < 0f)
        {
            // Going Left
            if (currentAnimationDirection != 2)
            {
                animator.SetInteger("Side", 2);
                currentAnimationDirection = 2;
            }
        }
    }

    private void UpdateAnimator()
    {
        UpdateSpriteFacing();

        if (pushAnimTimer > 0f)
            pushAnimTimer -= Time.deltaTime;

        if (animator == null)
            return;

        float horizontalSpeed = Mathf.Abs(horizontalVelocity);

        animator.SetFloat("Speed", horizontalSpeed);
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetFloat("VerticalVelocity", verticalVelocity);
        animator.SetBool("IsWallSliding", isWallSliding);
        animator.SetBool("IsDashing", currentState == PlayerState.Dashing);
        animator.SetBool("IsPushing", pushAnimTimer > 0f && isGrounded);
    }

    // Vira o sprite para o lado em que o player olha e espelha o offset do
    // collider junto, para o corpo continuar alinhado com a arte.
    private void UpdateSpriteFacing()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = facingDirection < 0f;

        if (bodyCollider != null && colliderOffsetX > 0f)
        {
            Vector2 offset = bodyCollider.offset;
            offset.x = colliderOffsetX * facingDirection;
            bodyCollider.offset = offset;
        }
    }

    #endregion

    private void OnDestroy()
    {
        CancelInvoke();

        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandleHealthChanged;

        if (InputManager.Instance == null)
            return;

        InputManager.Instance.OnPlayerMove -= HandleMovement;
        InputManager.Instance.OnJump -= HandleJump;
        InputManager.Instance.OnDash -= HandleDash;

        // InputManager.Instance.OnAttack -= HandleAttack;
    }
}
