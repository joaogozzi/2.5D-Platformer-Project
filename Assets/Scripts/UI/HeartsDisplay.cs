using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mostra a vida do player como corações de papelão.
///
/// Cada coração vale "Health Per Heart" de vida (padrão 20, então 100 de vida = 5 corações).
/// O coração cheio é um Image "Filled" por cima do coração vazio, então dano
/// parcial (ex.: 15) aparece como um pedaço do coração.
/// Os corações são criados sozinhos dentro deste objeto; ajuste tamanho e espaçamento
/// aqui no Inspector.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class HeartsDisplay : MonoBehaviour
{
    [Header("Player")]
    [Tooltip("Se ficar vazio, procura o objeto com a tag Player.")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private float healthPerHeart = 20f;

    [Header("Sprites")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite emptyHeart;

    [Header("Layout")]
    [SerializeField] private float heartSize = 72f;
    [SerializeField] private float spacing = 6f;

    [Header("Feedback")]
    [Tooltip("O coração que perdeu vida dá um 'pulo' rápido.")]
    [SerializeField] private float punchScale = 1.35f;
    [SerializeField] private float punchDuration = 0.25f;
    [Tooltip("Quando sobra só 1 coração, ele pulsa.")]
    [SerializeField] private bool pulseWhenLow = true;

    private readonly List<Image> fills = new List<Image>();
    private readonly List<RectTransform> hearts = new List<RectTransform>();
    private float lastHealth = -1f;
    private float lastMax = -1f;
    private bool subscribed;

    private void Start()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerHealth = player.GetComponentInChildren<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning($"{name}: nenhum PlayerHealth encontrado para os corações.", this);
            return;
        }

        Subscribe();
    }

    /// <summary>Troca o player que os corações acompanham (usado pelo GameplayInterface).</summary>
    public void SetPlayer(PlayerHealth health)
    {
        if (health == null || health == playerHealth && subscribed)
            return;

        if (playerHealth != null && subscribed)
            playerHealth.OnHealthChanged -= Refresh;

        subscribed = false;
        playerHealth = health;
        Subscribe();
    }

    private void Subscribe()
    {
        if (subscribed || playerHealth == null)
            return;

        playerHealth.OnHealthChanged += Refresh;
        subscribed = true;

        Refresh(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    private void OnDestroy()
    {
        if (playerHealth != null && subscribed)
            playerHealth.OnHealthChanged -= Refresh;
    }

    private void Update()
    {
        if (!pulseWhenLow || hearts.Count == 0 || lastHealth <= 0f || lastHealth > healthPerHeart)
            return;

        // Último coração pulsando (tempo real, funciona com o jogo pausado).
        int index = Mathf.Clamp(Mathf.CeilToInt(lastHealth / healthPerHeart) - 1, 0, hearts.Count - 1);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.08f;
        hearts[index].localScale = Vector3.one * pulse;
    }

    public void Refresh(float current, float max)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt(max / Mathf.Max(1f, healthPerHeart)));

        if (count != hearts.Count || !Mathf.Approximately(max, lastMax))
            Build(count);

        for (int i = 0; i < fills.Count; i++)
        {
            float amount = Mathf.Clamp01((current - i * healthPerHeart) / healthPerHeart);
            float previous = lastHealth < 0f ? amount : Mathf.Clamp01((lastHealth - i * healthPerHeart) / healthPerHeart);

            fills[i].fillAmount = amount;

            if (!Mathf.Approximately(amount, previous) && isActiveAndEnabled)
                StartCoroutine(Punch(hearts[i]));
            else
                hearts[i].localScale = Vector3.one;
        }

        lastHealth = current;
        lastMax = max;
    }

    private void Build(int count)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        fills.Clear();
        hearts.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject heart = new GameObject($"Heart {i + 1}", typeof(RectTransform));
            RectTransform rect = (RectTransform)heart.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(heartSize, heartSize);
            rect.anchoredPosition = new Vector2(heartSize * 0.5f + i * (heartSize + spacing), 0f);

            Image back = heart.AddComponent<Image>();
            back.sprite = emptyHeart;
            back.preserveAspect = true;
            back.raycastTarget = false;

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform));
            RectTransform fillRect = (RectTransform)fillObject.transform;
            fillRect.SetParent(rect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

            Image fill = fillObject.AddComponent<Image>();
            fill.sprite = fullHeart;
            fill.preserveAspect = true;
            fill.raycastTarget = false;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            hearts.Add(rect);
            fills.Add(fill);
        }
    }

    private IEnumerator Punch(RectTransform heart)
    {
        float elapsed = 0f;

        while (elapsed < punchDuration)
        {
            float t = elapsed / punchDuration;
            float scale = Mathf.Lerp(punchScale, 1f, t * t);
            heart.localScale = Vector3.one * scale;

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        heart.localScale = Vector3.one;
    }
}
