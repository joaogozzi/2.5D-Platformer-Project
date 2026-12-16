using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de vida do boss (topo da tela). Um pedaço por hit que o boss aguenta.
/// Aparece sozinha quando a luta começa e some quando o boss é derrotado ou a luta reinicia.
/// Se "Boss" ficar vazio, procura o WardenBoss da cena.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] private WardenBoss boss;
    [SerializeField] private string bossName = "THE CARTON WARDEN";

    [Header("UI")]
    [SerializeField] private TMP_Text nameLabel;
    [Tooltip("Onde os pedaços da barra são criados (com um Horizontal Layout Group).")]
    [SerializeField] private RectTransform pipContainer;
    [SerializeField] private Sprite fullPip;
    [SerializeField] private Sprite emptyPip;

    [Header("Animation")]
    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float hitPunchScale = 1.4f;
    [SerializeField] private float hitShakeAmount = 10f;

    private readonly List<Image> pips = new List<Image>();
    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 basePosition;
    private int shownHits = -1;
    private float shakeTime;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        if (nameLabel != null)
            nameLabel.text = bossName;
    }

    private void Update()
    {
        if (boss == null)
            boss = FindFirstObjectByType<WardenBoss>();

        bool visible = boss != null && boss.IsFightActive;

        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);

        if (boss == null)
            return;

        if (pips.Count != boss.MaxHits)
            Build(boss.MaxHits);

        int hits = boss.HitsLeft;

        if (hits != shownHits)
        {
            // Perdeu um pedaço: ele "pula" e a barra treme.
            if (shownHits > hits && visible)
            {
                for (int i = hits; i < shownHits && i < pips.Count; i++)
                    StartCoroutine(Punch(pips[i].rectTransform));

                shakeTime = 0.3f;
            }

            for (int i = 0; i < pips.Count; i++)
                pips[i].sprite = i < hits ? fullPip : emptyPip;

            shownHits = hits;
        }

        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            float strength = hitShakeAmount * Mathf.Clamp01(shakeTime / 0.3f);
            rect.anchoredPosition = basePosition + Random.insideUnitCircle * strength;
        }
        else
        {
            rect.anchoredPosition = basePosition;
        }
    }

    private void Build(int count)
    {
        if (pipContainer == null)
            pipContainer = rect;

        for (int i = pipContainer.childCount - 1; i >= 0; i--)
            Destroy(pipContainer.GetChild(i).gameObject);

        pips.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject pip = new GameObject($"Pip {i + 1}", typeof(RectTransform), typeof(Image));
            pip.transform.SetParent(pipContainer, false);

            Image image = pip.GetComponent<Image>();
            image.sprite = fullPip;
            image.preserveAspect = true;
            image.raycastTarget = false;
            pips.Add(image);
        }

        shownHits = -1;
    }

    private IEnumerator Punch(RectTransform target)
    {
        float elapsed = 0f;
        const float duration = 0.3f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            target.localScale = Vector3.one * Mathf.Lerp(hitPunchScale, 1f, t * t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        target.localScale = Vector3.one;
    }
}
