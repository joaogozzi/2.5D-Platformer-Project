using System.Collections;
using UnityEngine;

/// <summary>
/// Pisca o personagem de branco quando leva dano.
///
/// Não precisa adicionar nada na cena: os scripts de vida chamam
///     DamageFlash.Play(gameObject);
/// e este componente é criado sozinho na primeira vez.
///
/// Como funciona: cria um sprite filho ("Damage Flash") que copia o sprite atual
/// do personagem e o desenha todo branco por cima, sumindo em ~0.12s.
/// Assim o material original do personagem nunca é trocado.
/// </summary>
[DisallowMultipleComponent]
public class DamageFlash : MonoBehaviour
{
    private const string ShaderResource = "CardboardSpriteFlash";

    // Desligado pelas opções (acessibilidade: sem flashes).
    public static bool Enabled = true;

    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.12f;

    private static Material sharedFlashMaterial;
    private static bool warnedMissingShader;

    private SpriteRenderer source;
    private SpriteRenderer overlay;
    private Coroutine routine;

    /// <summary>Faz o objeto piscar (adiciona o componente se ainda não tiver).</summary>
    public static void Play(GameObject target)
    {
        if (target == null || !Enabled)
            return;

        DamageFlash flash = target.GetComponent<DamageFlash>();

        if (flash == null)
            flash = target.AddComponent<DamageFlash>();

        flash.Flash();
    }

    public void Flash()
    {
        if (!isActiveAndEnabled || !EnsureOverlay())
            return;

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        overlay.enabled = true;

        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            float alpha = 1f - elapsed / flashDuration;
            overlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * alpha);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        overlay.enabled = false;
        routine = null;
    }

    // Copia o frame atual do personagem (a animação continua por baixo).
    private void LateUpdate()
    {
        if (overlay == null || !overlay.enabled || source == null)
            return;

        overlay.sprite = source.sprite;
        overlay.sortingLayerID = source.sortingLayerID;
        overlay.sortingOrder = source.sortingOrder + 1;

        // O shader do flash não sabe do flipX, então o espelhamento vai na escala.
        overlay.flipX = false;
        overlay.flipY = false;
        overlay.transform.localScale = new Vector3(source.flipX ? -1f : 1f, source.flipY ? -1f : 1f, 1f);

        if (!source.enabled)
            overlay.enabled = false;
    }

    private bool EnsureOverlay()
    {
        if (overlay != null)
            return true;

        source = FindSourceRenderer();

        if (source == null)
            return false;

        Material material = GetFlashMaterial();

        if (material == null)
            return false;

        GameObject child = new GameObject("Damage Flash");
        child.transform.SetParent(source.transform, false);

        overlay = child.AddComponent<SpriteRenderer>();
        overlay.sharedMaterial = material;
        overlay.enabled = false;

        return true;
    }

    private SpriteRenderer FindSourceRenderer()
    {
        if (TryGetComponent(out SpriteRenderer own))
            return own;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].gameObject.name != "Damage Flash")
                return renderers[i];
        }

        return null;
    }

    private static Material GetFlashMaterial()
    {
        if (sharedFlashMaterial != null)
            return sharedFlashMaterial;

        Shader shader = Resources.Load<Shader>(ShaderResource);

        if (shader == null)
        {
            if (!warnedMissingShader)
                Debug.LogWarning($"DamageFlash: shader 'Resources/{ShaderResource}.shader' não encontrado.");

            warnedMissingShader = true;
            return null;
        }

        sharedFlashMaterial = new Material(shader) { name = "Damage Flash (Runtime)" };
        return sharedFlashMaterial;
    }
}
