using UnityEngine;

/// <summary>
/// Aviso do feixe da fase 3: uma linha de mira com setas que correm na direção
/// do feixe. Pisca cada vez mais rápido e fica mais grossa até o disparo.
/// O WardenBoss chama Show() antes de ativar o objeto; sem essa chamada ela
/// funciona como uma linha simples apontando para a direita.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BeamTelegraph : MonoBehaviour
{
    [Header("Line")]
    [SerializeField] private Sprite[] scrollFrames;
    [SerializeField] private float scrollFramesPerSecond = 16f;
    [SerializeField] private float lineStartThickness = 0.5f;
    [SerializeField] private float lineEndThickness = 0.85f;
    [SerializeField] private Color lineColor = Color.white;

    [Header("Pulse")]
    [SerializeField] private float startPulseSpeed = 6f;
    [SerializeField] private float endPulseSpeed = 22f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.35f;

    private const float TileHeight = 0.5f;

    private SpriteRenderer lineRenderer;
    private float duration = 1f;
    private float elapsed;
    private float direction = 1f;
    private float baseWidth;

    private void Awake()
    {
        lineRenderer = GetComponent<SpriteRenderer>();
        baseWidth = lineRenderer.size.x;
        lineRenderer.size = new Vector2(baseWidth, TileHeight);
    }

    /// <summary>Configura o aviso: direção do feixe (+1 = vai para a direita)
    /// e quanto tempo falta para o disparo.</summary>
    public void Show(float beamDirection, float tellTime)
    {
        direction = beamDirection >= 0f ? 1f : -1f;
        duration = Mathf.Max(tellTime, 0.05f);
        elapsed = 0f;
    }

    private void OnEnable()
    {
        elapsed = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);

        // Setas correndo: os frames já são deslocados; espelhar inverte o sentido.
        lineRenderer.flipX = direction < 0f;

        if (scrollFrames != null && scrollFrames.Length > 0)
        {
            int frame = Mathf.FloorToInt(elapsed * scrollFramesPerSecond) % scrollFrames.Length;
            lineRenderer.sprite = scrollFrames[frame];
        }

        // Engrossa e pulsa mais rápido perto do disparo.
        float thickness = Mathf.Lerp(lineStartThickness, lineEndThickness, progress * progress);
        Vector3 lineScale = transform.localScale;
        lineScale.y = thickness / TileHeight;
        transform.localScale = lineScale;

        float pulseSpeed = Mathf.Lerp(startPulseSpeed, endPulseSpeed, progress);
        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * pulseSpeed);
        float alpha = Mathf.Lerp(minAlpha, 1f, Mathf.Max(pulse, progress * 0.8f));

        Color color = lineColor;
        color.a *= alpha;
        lineRenderer.color = color;
    }
}
