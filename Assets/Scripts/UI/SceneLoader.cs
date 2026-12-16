using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("SceneLoader: nome de cena vazio ou não configurado no Inspector.");
            return;
        }

        Time.timeScale = 1f;
        AudioManager.SetPaused(false);

        // Fade preto antes de trocar de cena (ver ScreenFader).
        ScreenFader.FadeAndLoad(sceneName);
    }

    public static void ReloadCurrentScene()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
