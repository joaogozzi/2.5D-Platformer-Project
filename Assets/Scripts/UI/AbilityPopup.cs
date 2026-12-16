using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Mensagem "Habilidade desbloqueada" que aparece quando o player pega um totem.
/// Escuta o PlayerAbilities sozinho (não precisa ligar nada no AbilityPickup).
/// Os textos de cada habilidade ficam aqui no Inspector.
/// O jogo continua rodando enquanto a mensagem aparece.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class AbilityPopup : MonoBehaviour
{
    [Serializable]
    public class AbilityText
    {
        public PlayerAbility ability;
        public string title;
        [TextArea] public string description;
    }

    [Header("UI")]
    [SerializeField] private TMP_Text headerLabel;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text descriptionLabel;

    [Header("Texts")]
    [SerializeField] private string header = "NEW ABILITY!";
    [SerializeField] private AbilityText[] texts =
    {
        new AbilityText { ability = PlayerAbility.DoubleJump, title = "DOUBLE JUMP", description = "Press <b>SPACE</b> again while in the air." },
        new AbilityText { ability = PlayerAbility.WallJump, title = "WALL JUMP", description = "Hold toward a wall to slide, then press <b>SPACE</b> to jump off it." },
        new AbilityText { ability = PlayerAbility.Dash, title = "DASH", description = "Press <b>SHIFT</b> to dash. Dash into cracked cardboard walls to break them!" },
    };

    [Header("Timing")]
    [SerializeField] private float showDuration = 4f;
    [SerializeField] private float fadeTime = 0.3f;

    [Header("Audio")]
    [SerializeField] private AudioClip showSound;

    private CanvasGroup group;
    private PlayerAbilities abilities;
    private Coroutine routine;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            abilities = player.GetComponentInChildren<PlayerAbilities>();

        if (abilities != null)
            abilities.OnAbilityUnlocked += Show;
    }

    private void OnDestroy()
    {
        if (abilities != null)
            abilities.OnAbilityUnlocked -= Show;
    }

    public void Show(PlayerAbility ability)
    {
        AbilityText text = Array.Find(texts, t => t.ability == ability);

        if (headerLabel != null) headerLabel.text = header;
        if (titleLabel != null) titleLabel.text = text != null ? text.title : ability.ToString().ToUpper();
        if (descriptionLabel != null) descriptionLabel.text = text != null ? text.description : "";

        AudioManager.PlayUI(showSound);

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        Transform panel = transform;
        float elapsed = 0f;

        // Entra "pulando".
        while (elapsed < fadeTime)
        {
            float t = elapsed / fadeTime;
            group.alpha = t;
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, 1f + 1.7f * Mathf.Pow(t - 1f, 3f) + 0.7f * Mathf.Pow(t - 1f, 2f));
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        group.alpha = 1f;
        panel.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(showDuration);

        elapsed = 0f;

        while (elapsed < fadeTime)
        {
            group.alpha = 1f - elapsed / fadeTime;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        group.alpha = 0f;
        routine = null;
    }
}
