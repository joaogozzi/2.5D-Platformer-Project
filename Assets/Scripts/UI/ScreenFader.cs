using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fade preto entre cenas. Criado sozinho quando o jogo abre (não precisa estar na cena).
/// O SceneLoader usa: SceneLoader.LoadScene("Nome") já faz fade out -> carrega -> fade in.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    private const float FadeTime = 0.4f;

    private static ScreenFader instance;

    private CanvasGroup group;
    private bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        Ensure().FadeIn();
        SceneManager.sceneLoaded += (scene, mode) => Ensure().FadeIn();
    }

    private static ScreenFader Ensure()
    {
        if (instance != null)
            return instance;

        GameObject go = new GameObject("Screen Fader");
        DontDestroyOnLoad(go);

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        instance = go.AddComponent<ScreenFader>();
        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 1f;
        instance.group.blocksRaycasts = true;

        GameObject imageObject = new GameObject("Black", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(go.transform, false);
        RectTransform rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        imageObject.GetComponent<Image>().color = Color.black;

        return instance;
    }

    /// <summary>Escurece a tela e carrega a cena.</summary>
    public static void FadeAndLoad(string sceneName)
    {
        ScreenFader fader = Ensure();

        if (fader.loading)
            return;

        fader.StopAllCoroutines();
        fader.StartCoroutine(fader.LoadRoutine(sceneName));
    }

    private void FadeIn()
    {
        loading = false;
        StopAllCoroutines();
        StartCoroutine(Fade(1f, 0f));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;
        yield return Fade(group.alpha, 1f);
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = true;
        float elapsed = 0f;

        while (elapsed < FadeTime)
        {
            group.alpha = Mathf.Lerp(from, to, elapsed / FadeTime);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        group.alpha = to;
        group.blocksRaycasts = to > 0.5f;
    }
}
