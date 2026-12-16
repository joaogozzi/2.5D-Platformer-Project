using UnityEngine;

public class PauseController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject pausePanel;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName;

    [Header("Settings")]
    [Tooltip("Opcional: painel de opções (SettingsMenu) aberto pelo botão Settings.")]
    [SerializeField] private SettingsMenu settingsMenu;

    [Header("Audio")]
    [SerializeField] private AudioClip pauseSound;
    [SerializeField] private AudioClip resumeSound;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        InputManager.Instance.OnPause += TogglePause;
    }

    void TogglePause()
    {
        if (IsPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;

        AudioManager.SetPaused(true);
        AudioManager.PlayUI(pauseSound);

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        AudioManager.SetPaused(false);
        AudioManager.PlayUI(resumeSound);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);
    }

    // Ligue no OnClick do botão "Settings" do menu de pause.
    public void OpenSettings()
    {
        if (settingsMenu != null)
            settingsMenu.Open();
    }

    public void RestartLevel()
    {
        AudioManager.SetPaused(false);
        SceneLoader.ReloadCurrentScene();
    }

    public void GoToMainMenu()
    {
        AudioManager.SetPaused(false);
        SceneLoader.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        SceneLoader.QuitGame();
    }

    private void OnDestroy()
    {
        InputManager.Instance.OnPause -= TogglePause;
    }
}
