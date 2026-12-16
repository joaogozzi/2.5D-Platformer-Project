using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Carton Warden: chefe final em 3 fases. Só toma dano por stomp, e só
/// enquanto a cabeça está vulnerável (atordoado, ventilando ou recarregando).
///
/// Fase 1 (6 -> 4 hits): investidas, ondas de choque e minions. Empurrar uma
///   caixa-corpo no caminho da investida atordoa o boss.
/// Fase 2 (4 -> 2 hits): fica no poleiro central, atira rajadas em leque e
///   ventila depois de cada rajada; chão de espinhos em ciclo.
/// Fase 3 (2 -> 0 hits): o chão do meio cai, o boss paira sobre o buraco,
///   dispara feixes baixos/altos e pousa na plataforma flutuante para recarregar.
///
/// Herda de EnemyController: o PlayerStompDetector chama Kill(), que aqui
/// foi sobrescrito para causar 1 hit em vez de matar.
/// </summary>
public class WardenBoss : EnemyController
{
    #region Variables

    [Header("Boss: Fight")]
    [SerializeField] private int maxHits = 6;
    [SerializeField] private Transform playerTarget;
    [SerializeField] private GameObject headGlow;
    [SerializeField] private float roarDuration = 1f;
    [SerializeField] private float pauseBetweenAttacks = 0.5f;

    [Header("Boss: Defeat")]
    [SerializeField] private GameObject endScreenPanel;
    [SerializeField] private float defeatSlowMotionScale = 0.3f;
    [SerializeField] private float defeatSlowMotionDuration = 1.2f;

    // Os sons tocam junto com as animações (ver SetTrigger). Deixe vazio o que não tiver.
    // Os campos de áudio do "Enemy" (alert, hurt, death, attack) não são usados pelo boss.
    [Header("Boss: Audio")]
    [SerializeField] private AudioClip roarSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip vulnerableSound;
    [SerializeField] private AudioClip chargeTellSound;
    [SerializeField] private AudioClip chargeSound;
    [SerializeField] private AudioClip stunnedSound;
    [SerializeField] private AudioClip slamTellSound;
    [SerializeField] private AudioClip slamSound;
    [SerializeField] private AudioClip leapSound;
    [SerializeField] private AudioClip volleySound;
    [SerializeField] private AudioClip summonSound;
    [SerializeField] private AudioClip beamTellSound;
    [SerializeField] private AudioClip beamSound;
    [SerializeField] private AudioClip rechargeSound;
    [SerializeField] private AudioClip defeatSound;

    [Header("Arena")]
    [SerializeField] private Transform arenaLeft;
    [SerializeField] private Transform arenaRight;
    [SerializeField] private float arenaHeight = 20f;
    [SerializeField] private Transform perchPoint;
    [SerializeField] private Transform hoverPoint;
    [SerializeField] private Transform floatingPlatformPoint;
    [SerializeField] private GameObject breakableFloor;
    [SerializeField] private TimedHazard spikeFloor;
    [SerializeField] private float leapDuration = 0.8f;
    [SerializeField] private float leapArcHeight = 3f;

    [Header("Phase 1: Charge and Slam")]
    [SerializeField] private float chargeTellTime = 0.8f;
    [SerializeField] private float chargeSpeed = 9f;
    [SerializeField] private float chargeMaxDuration = 3f;
    [SerializeField] private float chargeEdgeMargin = 1f;
    [SerializeField] private float stunDuration = 3f;
    [SerializeField] private string corpseBoxTag = "CorpseBox";
    [SerializeField] private float slamTellTime = 0.6f;
    [SerializeField] private MovingHazard shockwavePrefab;
    [SerializeField] private Vector2 shockwaveSpawnOffset = new Vector2(1.5f, 0f);
    // 1 = invoca minions a cada ciclo (investida + slam), então a primeira
    // caixa-corpo já aparece no primeiro ciclo. O limite de vivos é maxMinionsAlive.
    [SerializeField] private int chargesBetweenSummons = 1;

    [Header("Minions")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private Transform[] minionSpawnPoints;
    [SerializeField] private Transform ledgeMinionPoint;
    [SerializeField] private int maxMinionsAlive = 2;
    [SerializeField] private float summonTellTime = 0.5f;

    [Header("Phase 2: Perch")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 8f;
    [SerializeField] private float spreadAngle = 15f;
    [SerializeField] private float volleyTellTime = 0.5f;
    [SerializeField] private float ventDuration = 2.5f;

    [Header("Phase 3: Collapse")]
    [SerializeField] private MovingHazard beamPrefab;
    [SerializeField] private Transform lowBeamHeight;
    [SerializeField] private Transform highBeamHeight;
    [SerializeField] private GameObject beamTelegraph;
    [SerializeField] private float beamTellTime = 1f;
    [SerializeField] private float rechargeDuration = 3f;
    [SerializeField] private float collapseTellTime = 0.6f;

    public event Action OnFightStarted;
    public event Action OnDefeated;

    // Disparado a cada animação do boss ("Slam", "BeamTell"...). Usado pela iluminação da arena.
    public event Action<string> OnAnimationTrigger;

    public int HitsLeft => hitsLeft;
    public int MaxHits => maxHits;

    // Usado pela barra de vida do boss.
    public bool IsFightActive => fightStarted && !isDead;

    private int hitsLeft;
    private int currentPhase;
    private int chargesSinceSummon;
    private bool fightStarted;
    private bool isVulnerable;
    private bool isHovering;
    private bool isCharging;
    private bool hitBoxWhileCharging;
    private bool hitWhileVulnerable;
    private bool summonedFinalMinion;
    private bool nextBeamFromLeft = true;

    private readonly List<GameObject> spawnedMinions = new List<GameObject>();

    #endregion

    #region Unity Methods

    protected override void Awake()
    {
        // O boss não patrulha, então não precisa de detecção de borda
        // (e não deve gerar o aviso de "Ground Layer" da classe base).
        useEdgeDetection = false;
        corpsePrefab = null;

        base.Awake();

        hitsLeft = maxHits;

        if (playerTarget != null)
            player = playerTarget;

        SetVulnerable(false);

        if (beamTelegraph != null)
            beamTelegraph.SetActive(false);
    }

    // Minions vivos não colidem com o boss: senão ele fica preso em cima deles.
    // (As caixas-corpo continuam colidindo: é batendo nelas na investida que ele fica atordoado.)
    private void IgnoreBossCollisions(GameObject other)
    {
        if (other == null)
            return;

        Collider2D[] bossColliders = GetComponentsInChildren<Collider2D>(true);
        Collider2D[] otherColliders = other.GetComponentsInChildren<Collider2D>(true);

        foreach (Collider2D mine in bossColliders)
        {
            foreach (Collider2D theirs in otherColliders)
                Physics2D.IgnoreCollision(mine, theirs, true);
        }
    }

    // Se o ponto de spawn estiver embaixo/encostado no boss, o minion nasce ao lado dele.
    private Vector3 SafeSpawnPosition(Vector3 position)
    {
        if (bodyCollider == null)
            return position;

        Bounds bounds = bodyCollider.bounds;
        const float margin = 1.2f;

        bool sameHeight = position.y < bounds.max.y && position.y > bounds.min.y - 1f;
        bool underBoss = position.x > bounds.min.x - margin && position.x < bounds.max.x + margin;

        if (!sameHeight || !underBoss)
            return position;

        float side = position.x >= bounds.center.x ? 1f : -1f;
        float x = side > 0f ? bounds.max.x + margin : bounds.min.x - margin;

        if (arenaLeft != null && arenaRight != null)
        {
            float minX = Mathf.Min(arenaLeft.position.x, arenaRight.position.x) + 0.5f;
            float maxX = Mathf.Max(arenaLeft.position.x, arenaRight.position.x) - 0.5f;

            // Sem espaço desse lado: nasce do outro lado do boss.
            if (x < minX || x > maxX)
                x = side > 0f ? bounds.min.x - margin : bounds.max.x + margin;

            x = Mathf.Clamp(x, minX, maxX);
        }

        position.x = x;
        return position;
    }

    #endregion

    #region Public API

    // Chamado pelo BossArenaTrigger quando o player entra na arena.
    public void StartFight()
    {
        if (fightStarted || isDead)
            return;

        fightStarted = true;

        if (playerTarget != null)
            player = playerTarget;

        OnFightStarted?.Invoke();

        StartCoroutine(BossLoop());
    }

    // Chamado pelo BossArenaTrigger quando o player morre: volta tudo ao início.
    public void ResetFight()
    {
        if (isDead)
            return;

        StopAllCoroutines();

        fightStarted = false;
        hitsLeft = maxHits;
        currentPhase = 0;
        chargesSinceSummon = 0;
        summonedFinalMinion = false;
        isHovering = false;
        isCharging = false;
        hitBoxWhileCharging = false;
        hitWhileVulnerable = false;
        horizontalVelocity = 0f;
        verticalVelocity = 0f;

        SetVulnerable(false);

        if (beamTelegraph != null)
            beamTelegraph.SetActive(false);

        if (breakableFloor != null)
            breakableFloor.SetActive(true);

        if (spikeFloor != null)
            spikeFloor.enabled = false;

        ClearMinions();
        ClearCorpseBoxes();

        PlaceAt(spawnPosition);
    }

    #endregion

    #region Damage

    // O boss só leva dano por stomp (Kill). Dano comum (projéteis, armadilhas) é ignorado.
    public override void TakeDamage(float amount)
    {
    }

    // Chamado pelo PlayerStompDetector. Cabeça blindada = nada acontece
    // (o player ainda quica). Cabeça brilhando = 1 hit.
    public override void Kill()
    {
        if (isDead || !fightStarted || !isVulnerable)
            return;

        hitsLeft--;
        hitWhileVulnerable = true;

        DamageFlash.Play(gameObject);
        CameraShake.Shake(0.3f, 0.3f);
        ParticleFX.Play(ParticleEffect.BossHit, HeadPosition());

        SetVulnerable(false);
        SetTrigger("Hurt");

        if (hitsLeft <= 0)
        {
            Defeat();
            return;
        }

        // Na fase 2, cada hit joga o player para a parede oposta.
        if (currentPhase == 2)
            KnockPlayerAway();
    }

    private void Defeat()
    {
        StopAllCoroutines();

        horizontalVelocity = 0f;
        isCharging = false;

        if (spikeFloor != null)
            spikeFloor.enabled = false;

        if (beamTelegraph != null)
            beamTelegraph.SetActive(false);

        ClearMinions();

        OnDefeated?.Invoke();

        CameraShake.Shake(0.6f, 1f);
        ParticleFX.Play(ParticleEffect.BossDefeat, bodyCollider != null ? bodyCollider.bounds.center : transform.position);

        SetTrigger("Defeat");

        // Inicia antes do Die(), que desliga este componente.
        StartCoroutine(DefeatSequence());

        Die();
    }

    private Vector3 HeadPosition()
    {
        if (bodyCollider == null)
            return transform.position + Vector3.up * 3f;

        Bounds bounds = bodyCollider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y - 0.4f, 0f);
    }

    private Vector3 FeetPosition()
    {
        if (bodyCollider == null)
            return transform.position;

        Bounds bounds = bodyCollider.bounds;
        return new Vector3(bounds.center.x, bounds.min.y, 0f);
    }

    private IEnumerator DefeatSequence()
    {
        Time.timeScale = defeatSlowMotionScale;

        yield return new WaitForSecondsRealtime(defeatSlowMotionDuration);

        Time.timeScale = 0f;

        if (endScreenPanel != null)
            endScreenPanel.SetActive(true);
    }

    #endregion

    #region Boss Loop

    private IEnumerator BossLoop()
    {
        while (!isDead)
        {
            int phase = GetPhaseForHits(hitsLeft);

            if (phase != currentPhase)
            {
                yield return StartCoroutine(PhaseTransition(phase));
                currentPhase = phase;
                continue;
            }

            if (phase == 1)
                yield return StartCoroutine(Phase1Cycle());
            else if (phase == 2)
                yield return StartCoroutine(Phase2Cycle());
            else
                yield return StartCoroutine(Phase3Cycle());
        }
    }

    // 6 hits: 6-5 = fase 1, 4-3 = fase 2, 2-1 = fase 3.
    private int GetPhaseForHits(int hits)
    {
        if (hits > maxHits * 2 / 3)
            return 1;

        if (hits > maxHits / 3)
            return 2;

        return 3;
    }

    private bool PhaseChanged()
    {
        return GetPhaseForHits(hitsLeft) != currentPhase;
    }

    private IEnumerator PhaseTransition(int newPhase)
    {
        SetVulnerable(false);
        horizontalVelocity = 0f;

        if (newPhase == 1)
        {
            SetTrigger("Roar");
            yield return new WaitForSeconds(roarDuration);
            yield break;
        }

        if (newPhase == 2)
        {
            SetTrigger("Roar");
            KnockPlayerAway();
            yield return new WaitForSeconds(roarDuration);

            yield return StartCoroutine(LeapTo(perchPoint));

            if (spikeFloor != null)
                spikeFloor.enabled = true;

            yield break;
        }

        // Fase 3: o chão do meio desaba e o boss passa a pairar.
        SetTrigger("SlamTell");
        yield return new WaitForSeconds(collapseTellTime);
        SetTrigger("Slam");
        CameraShake.Shake(0.5f, 0.6f);
        ParticleFX.Play(ParticleEffect.BossSlam, FeetPosition(), 1.5f);

        if (breakableFloor != null)
            breakableFloor.SetActive(false);

        if (spikeFloor != null)
            spikeFloor.enabled = false;

        isHovering = true;

        yield return StartCoroutine(LeapTo(hoverPoint));
    }

    #endregion

    #region Phase 1: Charge and Slam

    private IEnumerator Phase1Cycle()
    {
        yield return StartCoroutine(ChargeAttack());

        if (PhaseChanged())
            yield break;

        yield return StartCoroutine(SlamAttack());

        chargesSinceSummon++;

        if (chargesSinceSummon >= chargesBetweenSummons)
        {
            chargesSinceSummon = 0;
            yield return StartCoroutine(SummonMinions(minionSpawnPoints));
        }

        yield return new WaitForSeconds(pauseBetweenAttacks);
    }

    private IEnumerator ChargeAttack()
    {
        float direction = DirectionToPlayer();
        facingDirection = direction;

        SetTrigger("ChargeTell");
        yield return new WaitForSeconds(chargeTellTime);

        SetTrigger("Charge");
        SetBool("Charging", true);

        isCharging = true;
        hitBoxWhileCharging = false;

        float elapsed = 0f;

        while (elapsed < chargeMaxDuration && !hitBoxWhileCharging && !ReachedArenaEdge(direction))
        {
            horizontalVelocity = direction * chargeSpeed;
            elapsed += Time.deltaTime;
            yield return null;
        }

        horizontalVelocity = 0f;
        isCharging = false;
        SetBool("Charging", false);

        // Bateu numa caixa-corpo: atordoado, cabeça exposta.
        if (hitBoxWhileCharging)
        {
            SetTrigger("Stunned");
            yield return StartCoroutine(VulnerableWindow(stunDuration));
        }
    }

    private IEnumerator SlamAttack()
    {
        SetTrigger("SlamTell");
        yield return new WaitForSeconds(slamTellTime);

        SetTrigger("Slam");
        CameraShake.Shake(0.35f, 0.35f);
        ParticleFX.Play(ParticleEffect.BossSlam, FeetPosition());

        SpawnMovingHazard(shockwavePrefab, transform.position + new Vector3(-shockwaveSpawnOffset.x, shockwaveSpawnOffset.y, 0f), -1f);
        SpawnMovingHazard(shockwavePrefab, transform.position + new Vector3(shockwaveSpawnOffset.x, shockwaveSpawnOffset.y, 0f), 1f);
    }

    // Colisões do Rigidbody2D do boss: detecta a caixa-corpo durante a investida.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (DropOffIfStandingOn(collision))
            return;

        CheckCorpseBoxHit(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (DropOffIfStandingOn(collision))
            return;

        CheckCorpseBoxHit(collision.collider);
    }

    // Caixas/inimigos que o boss atravessou por estar EM CIMA deles.
    private readonly List<Collider2D> droppedThrough = new List<Collider2D>();

    // Se o boss cair em cima de uma caixa-corpo (ou de um inimigo), ele atravessa e vai
    // para o chão, em vez de ficar preso lá em cima. Batidas de LADO continuam valendo
    // (é assim que a investida acerta a caixa e deixa o boss atordoado).
    private bool DropOffIfStandingOn(Collision2D collision)
    {
        Collider2D other = collision.collider;

        bool isBox = other.CompareTag(corpseBoxTag) || other.GetComponentInParent<EnemyController>() != null;

        if (!isBox || droppedThrough.Contains(other))
            return false;

        bool standingOnIt = false;

        for (int i = 0; i < collision.contactCount; i++)
        {
            // Normal para cima = a caixa está embaixo do boss.
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                standingOnIt = true;
                break;
            }
        }

        if (!standingOnIt)
            return false;

        foreach (Collider2D mine in GetComponentsInChildren<Collider2D>(true))
            Physics2D.IgnoreCollision(mine, other, true);

        droppedThrough.Add(other);
        return true;
    }

    // Quando o boss sai de cima/de dentro da caixa, ela volta a ser sólida para ele.
    private void FixedUpdate()
    {
        if (droppedThrough.Count == 0 || bodyCollider == null)
            return;

        for (int i = droppedThrough.Count - 1; i >= 0; i--)
        {
            Collider2D other = droppedThrough[i];

            if (other == null)
            {
                droppedThrough.RemoveAt(i);
                continue;
            }

            if (bodyCollider.bounds.Intersects(other.bounds))
                continue;

            foreach (Collider2D mine in GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(mine, other, false);

            droppedThrough.RemoveAt(i);
        }
    }

    private void CheckCorpseBoxHit(Collider2D hitCollider)
    {
        if (!isCharging || hitBoxWhileCharging)
            return;

        if (!hitCollider.CompareTag(corpseBoxTag))
            return;

        hitBoxWhileCharging = true;

        GameObject box = hitCollider.attachedRigidbody != null ? hitCollider.attachedRigidbody.gameObject : hitCollider.gameObject;

        Destroy(box);
    }

    #endregion

    #region Phase 2: Perch

    private IEnumerator Phase2Cycle()
    {
        SetTrigger("VolleyTell");
        yield return new WaitForSeconds(volleyTellTime);

        SetTrigger("Volley");
        FireSpread();

        // Depois da rajada, a cabeça ventila: janela pra subir na parede e pisar.
        yield return StartCoroutine(VulnerableWindow(ventDuration));

        yield return new WaitForSeconds(pauseBetweenAttacks);
    }

    private void FireSpread()
    {
        if (projectilePrefab == null || player == null)
            return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up;
        Vector3 aim = player.position - origin;
        aim.z = 0f;
        aim.Normalize();

        float[] angles = { -spreadAngle, 0f, spreadAngle };

        foreach (float angle in angles)
        {
            Vector3 direction = Quaternion.Euler(0f, 0f, angle) * aim;

            GameObject projectile = Instantiate(projectilePrefab, origin, Quaternion.identity);

            if (projectile.TryGetComponent(out Rigidbody2D projectileBody))
            {
                projectileBody.gravityScale = 0f;
                projectileBody.linearVelocity = (Vector2)direction * projectileSpeed;
            }
        }
    }

    #endregion

    #region Phase 3: Collapse

    private IEnumerator Phase3Cycle()
    {
        yield return StartCoroutine(BeamSweep(lowBeamHeight));
        yield return StartCoroutine(BeamSweep(highBeamHeight));

        // Último hit: um minion na borda lateral (a caixa dele vira apoio extra).
        if (hitsLeft == 1 && !summonedFinalMinion && ledgeMinionPoint != null)
        {
            summonedFinalMinion = true;
            yield return StartCoroutine(SummonMinions(new[] { ledgeMinionPoint }));
        }

        // Pousa na plataforma flutuante para recarregar: janela de stomp.
        yield return StartCoroutine(LeapTo(floatingPlatformPoint));

        SetTrigger("Recharge");
        yield return StartCoroutine(VulnerableWindow(rechargeDuration));

        if (!isDead && hitsLeft > 0)
            yield return StartCoroutine(LeapTo(hoverPoint));

        yield return new WaitForSeconds(pauseBetweenAttacks);
    }

    private IEnumerator BeamSweep(Transform heightPoint)
    {
        if (beamPrefab == null || heightPoint == null || arenaLeft == null || arenaRight == null)
            yield break;

        float beamY = playerTarget.position.y;

        // Direção decidida antes do aviso, para ele mostrar de onde o feixe vem.
        float direction = nextBeamFromLeft ? 1f : -1f;
        float startX = nextBeamFromLeft ? arenaLeft.position.x : arenaRight.position.x;
        nextBeamFromLeft = !nextBeamFromLeft;

        // Linha de mira mostra a altura do feixe antes do disparo.
        if (beamTelegraph != null)
        {
            Vector3 telegraphPosition = beamTelegraph.transform.position;
            telegraphPosition.y = beamY;
            beamTelegraph.transform.position = telegraphPosition;

            if (beamTelegraph.TryGetComponent(out BeamTelegraph telegraphFX))
                telegraphFX.Show(direction, beamTellTime);

            beamTelegraph.SetActive(true);
        }

        SetTrigger("BeamTell");
        yield return new WaitForSeconds(beamTellTime);

        if (beamTelegraph != null)
            beamTelegraph.SetActive(false);

        SpawnMovingHazard(beamPrefab, new Vector3(startX, beamY, transform.position.z), direction);
        PlaySound(beamSound);

        // Espera o feixe atravessar a arena.
        float arenaWidth = Mathf.Abs(arenaRight.position.x - arenaLeft.position.x);
        yield return new WaitForSeconds(arenaWidth / Mathf.Max(beamPrefab.Speed, 0.1f));
    }

    #endregion

    #region Shared Actions

    private IEnumerator VulnerableWindow(float duration)
    {
        hitWhileVulnerable = false;
        SetVulnerable(true);
        PlaySound(vulnerableSound);

        float elapsed = 0f;

        while (elapsed < duration && !hitWhileVulnerable && !isDead)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        SetVulnerable(false);
    }

    private IEnumerator SummonMinions(Transform[] points)
    {
        if (minionPrefab == null || points == null || points.Length == 0)
            yield break;

        SetTrigger("Summon");
        yield return new WaitForSeconds(summonTellTime);

        spawnedMinions.RemoveAll(minion => minion == null);

        foreach (Transform point in points)
        {
            if (point == null)
                continue;

            if (spawnedMinions.Count >= maxMinionsAlive)
                break;

            GameObject minion = Instantiate(minionPrefab, SafeSpawnPosition(point.position), point.rotation);
            IgnoreBossCollisions(minion);
            spawnedMinions.Add(minion);
        }
    }

    // Salto em arco até um ponto. O Rigidbody2D sai da simulação durante o
    // salto, senão a física brigaria com a posição definida aqui.
    private IEnumerator LeapTo(Transform target)
    {
        if (target == null)
            yield break;

        SetTrigger("Leap");

        body.linearVelocity = Vector2.zero;
        body.simulated = false;

        Vector3 start = transform.position;
        Vector3 end = target.position;
        float elapsed = 0f;

        while (elapsed < leapDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / leapDuration);
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += Mathf.Sin(t * Mathf.PI) * leapArcHeight;

            transform.position = position;

            yield return null;
        }

        transform.position = end;

        horizontalVelocity = 0f;
        verticalVelocity = 0f;

        body.position = end;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
    }

    private void PlaceAt(Vector3 position)
    {
        transform.position = position;
        body.position = position;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
    }

    private void SpawnMovingHazard(MovingHazard prefab, Vector3 position, float direction)
    {
        if (prefab == null)
            return;

        MovingHazard hazard = Instantiate(prefab, position, Quaternion.identity);
        hazard.Launch(direction);
    }

    private void KnockPlayerAway()
    {
        if (player == null || !player.TryGetComponent(out PlayerCharacterController playerController))
            return;

        float direction = player.position.x >= transform.position.x ? 1f : -1f;

        playerController.ApplyKnockback(direction);
    }

    private float DirectionToPlayer()
    {
        if (player == null)
            return facingDirection;

        float difference = player.position.x - transform.position.x;

        return Mathf.Abs(difference) > InputDeadzone ? Mathf.Sign(difference) : facingDirection;
    }

    private bool ReachedArenaEdge(float direction)
    {
        if (arenaLeft == null || arenaRight == null)
            return false;

        if (direction > 0f)
            return transform.position.x >= arenaRight.position.x - chargeEdgeMargin;

        return transform.position.x <= arenaLeft.position.x + chargeEdgeMargin;
    }

    private void ClearMinions()
    {
        foreach (GameObject minion in spawnedMinions)
        {
            if (minion != null)
                Destroy(minion);
        }

        spawnedMinions.Clear();
    }

    // Remove as caixas-corpo que sobraram dentro da arena (ao reiniciar a luta).
    private void ClearCorpseBoxes()
    {
        if (arenaLeft == null || arenaRight == null)
            return;

        Vector3 center = new Vector3(
            (arenaLeft.position.x + arenaRight.position.x) * 0.5f,
            arenaLeft.position.y + arenaHeight * 0.5f,
            transform.position.z);

        // Physics2D.OverlapBoxAll usa o tamanho inteiro da caixa (não a metade, como no 3D).
        Vector2 size = new Vector2(
            Mathf.Abs(arenaRight.position.x - arenaLeft.position.x) + 2f,
            arenaHeight);

        foreach (Collider2D found in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (!found.CompareTag(corpseBoxTag))
                continue;

            GameObject box = found.attachedRigidbody != null ? found.attachedRigidbody.gameObject : found.gameObject;
            Destroy(box);
        }
    }

    private void SetVulnerable(bool vulnerable)
    {
        isVulnerable = vulnerable;

        if (headGlow != null)
            headGlow.SetActive(vulnerable);

        SetBool("Vulnerable", vulnerable);
    }

    #endregion

    #region Movement Overrides

    // O boss não usa patrulha/perseguição/ataque da base: toda a IA roda no BossLoop.
    // As corrotinas definem horizontalVelocity; o ApplyVelocity da base aplica no Rigidbody2D.
    protected override void UpdateState()
    {
        if (Mathf.Abs(horizontalVelocity) > InputDeadzone)
            facingDirection = Mathf.Sign(horizontalVelocity);
    }

    protected override void ApplyGravity()
    {
        // Pairando ou no meio de um salto: sem gravidade acumulando.
        if (isHovering || !body.simulated)
        {
            verticalVelocity = 0f;
            return;
        }

        base.ApplyGravity();
    }

    protected override void Patrol()
    {
    }

    protected override void Chase()
    {
    }

    protected override void Attack()
    {
    }

    #endregion

    #region Animation

    protected override void UpdateAnimator()
    {
        base.UpdateAnimator();

        SetBool("Hovering", isHovering);
    }

    private void SetTrigger(string parameter)
    {
        if (animator != null)
            animator.SetTrigger(parameter);

        PlaySound(SoundForTrigger(parameter));
        OnAnimationTrigger?.Invoke(parameter);
    }

    // Cada animação do boss tem o seu som.
    private AudioClip SoundForTrigger(string parameter)
    {
        switch (parameter)
        {
            case "Roar": return roarSound;
            case "Hurt": return hitSound;
            case "ChargeTell": return chargeTellSound;
            case "Charge": return chargeSound;
            case "Stunned": return stunnedSound;
            case "SlamTell": return slamTellSound;
            case "Slam": return slamSound;
            case "Leap": return leapSound;
            case "Volley": return volleySound;
            case "Summon": return summonSound;
            case "BeamTell": return beamTellSound;
            case "Recharge": return rechargeSound;
            case "Defeat": return defeatSound;
            default: return null;
        }
    }

    private void SetBool(string parameter, bool value)
    {
        if (animator != null)
            animator.SetBool(parameter, value);
    }

    #endregion

    #region Debug

    protected override void OnDrawGizmosSelected()
    {
        if (arenaLeft != null && arenaRight != null)
        {
            Gizmos.color = Color.yellow;

            Vector3 center = new Vector3(
                (arenaLeft.position.x + arenaRight.position.x) * 0.5f,
                arenaLeft.position.y + arenaHeight * 0.5f,
                transform.position.z);

            Vector3 size = new Vector3(Mathf.Abs(arenaRight.position.x - arenaLeft.position.x), arenaHeight, 1f);

            Gizmos.DrawWireCube(center, size);
        }

        Gizmos.color = Color.cyan;
        DrawPoint(perchPoint);
        DrawPoint(hoverPoint);
        DrawPoint(floatingPlatformPoint);

        Gizmos.color = Color.red;
        DrawPoint(lowBeamHeight);
        DrawPoint(highBeamHeight);
    }

    private void DrawPoint(Transform point)
    {
        if (point != null)
            Gizmos.DrawWireSphere(point.position, 0.4f);
    }

    #endregion
}
