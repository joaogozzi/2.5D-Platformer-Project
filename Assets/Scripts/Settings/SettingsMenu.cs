using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu de opções. Coloque no painel de Settings e arraste os controles que existirem
/// (todos são opcionais: o que ficar vazio é simplesmente ignorado).
///
/// Sliders de volume: Min 0, Max 1. Slider de Screen Shake: Min 0, Max 1.
/// Os dropdowns de resolução, FPS e qualidade são preenchidos sozinhos.
///
/// Botões: ligue o OnClick em Open() / Close() / ResetToDefaults().
/// Ao fechar, as opções são salvas.
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    [Header("Panel")]
    [Tooltip("O painel que abre/fecha. Se vazio, usa este próprio objeto.")]
    [SerializeField] private GameObject panel;
    [Tooltip("Opcional: painel que fica escondido enquanto as opções estão abertas (ex.: o menu de pause).")]
    [SerializeField] private GameObject previousPanel;

    [Header("Audio")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider uiSlider;
    [SerializeField] private Toggle muteToggle;
    [Tooltip("Opcional: textos que mostram a porcentagem (ex.: 80%).")]
    [SerializeField] private TMP_Text masterLabel;
    [SerializeField] private TMP_Text musicLabel;
    [SerializeField] private TMP_Text sfxLabel;
    [SerializeField] private TMP_Text uiLabel;
    [Tooltip("Som tocado ao soltar o slider de efeitos, para testar o volume.")]
    [SerializeField] private AudioClip sfxPreviewSound;

    [Header("Video")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle vsyncToggle;
    [SerializeField] private TMP_Dropdown frameRateDropdown;
    [SerializeField] private TMP_Dropdown qualityDropdown;

    [Header("Gameplay / Accessibility")]
    [SerializeField] private Slider screenShakeSlider;
    [SerializeField] private TMP_Text screenShakeLabel;
    [SerializeField] private Toggle particlesToggle;
    [SerializeField] private Toggle damageFlashToggle;

    private static readonly int[] FrameRates = { 30, 60, 120, 144, -1 };

    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private bool built;

    private GameObject Panel => panel != null ? panel : gameObject;

    #region Unity

    private void Awake()
    {
        BuildControls();
    }

    private void OnEnable()
    {
        GameSettings.OnChanged += RefreshValues;
        RefreshValues();
    }

    private void OnDisable()
    {
        GameSettings.OnChanged -= RefreshValues;
        GameSettings.Save();
    }

    #endregion

    #region Buttons

    public void Open()
    {
        if (previousPanel != null)
            previousPanel.SetActive(false);

        Panel.SetActive(true);
        RefreshValues();
    }

    public void Close()
    {
        GameSettings.Save();
        Panel.SetActive(false);

        if (previousPanel != null)
            previousPanel.SetActive(true);
    }

    public void ResetToDefaults()
    {
        GameSettings.ResetToDefaults();
    }

    #endregion

    #region Setup

    private void BuildControls()
    {
        if (built)
            return;

        built = true;

        Bind(masterSlider, GameSettings.SetMasterVolume);
        Bind(musicSlider, GameSettings.SetMusicVolume);
        Bind(sfxSlider, GameSettings.SetSfxVolume);
        Bind(uiSlider, GameSettings.SetUIVolume);
        Bind(screenShakeSlider, GameSettings.SetScreenShake);

        Bind(muteToggle, GameSettings.SetMuted);
        Bind(fullscreenToggle, GameSettings.SetFullscreen);
        Bind(vsyncToggle, GameSettings.SetVSync);
        Bind(particlesToggle, GameSettings.SetParticles);
        Bind(damageFlashToggle, GameSettings.SetDamageFlash);

        if (sfxSlider != null && sfxPreviewSound != null)
        {
            SliderReleaseHook hook = sfxSlider.gameObject.AddComponent<SliderReleaseHook>();
            hook.OnReleased = () => AudioManager.PlaySFX(sfxPreviewSound, null, 1f, 0f);
        }

        BuildResolutionDropdown();
        BuildFrameRateDropdown();
        BuildQualityDropdown();
    }

    private void BuildResolutionDropdown()
    {
        if (resolutionDropdown == null)
            return;

        resolutions.Clear();

        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(resolution.width, resolution.height);

            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        if (resolutions.Count == 0)
            resolutions.Add(new Vector2Int(Screen.width, Screen.height));

        List<string> options = new List<string>();

        foreach (Vector2Int size in resolutions)
            options.Add($"{size.x} x {size.y}");

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
        resolutionDropdown.onValueChanged.AddListener(index =>
        {
            Vector2Int size = resolutions[Mathf.Clamp(index, 0, resolutions.Count - 1)];
            GameSettings.SetResolution(size.x, size.y);
        });
    }

    private void BuildFrameRateDropdown()
    {
        if (frameRateDropdown == null)
            return;

        List<string> options = new List<string>();

        foreach (int fps in FrameRates)
            options.Add(fps > 0 ? $"{fps} FPS" : "Unlimited");

        frameRateDropdown.ClearOptions();
        frameRateDropdown.AddOptions(options);
        frameRateDropdown.onValueChanged.AddListener(index => GameSettings.SetTargetFrameRate(FrameRates[index]));
    }

    private void BuildQualityDropdown()
    {
        if (qualityDropdown == null)
            return;

        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
        qualityDropdown.onValueChanged.AddListener(GameSettings.SetQualityLevel);
    }

    private static void Bind(Slider slider, System.Action<float> setter)
    {
        if (slider == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(value => setter(value));
    }

    private static void Bind(Toggle toggle, System.Action<bool> setter)
    {
        if (toggle != null)
            toggle.onValueChanged.AddListener(value => setter(value));
    }

    #endregion

    #region Refresh

    // Atualiza os controles sem disparar os eventos (evita loop).
    private void RefreshValues()
    {
        Set(masterSlider, masterLabel, GameSettings.MasterVolume);
        Set(musicSlider, musicLabel, GameSettings.MusicVolume);
        Set(sfxSlider, sfxLabel, GameSettings.SfxVolume);
        Set(uiSlider, uiLabel, GameSettings.UIVolume);
        Set(screenShakeSlider, screenShakeLabel, GameSettings.ScreenShake);

        Set(muteToggle, GameSettings.Muted);
        Set(fullscreenToggle, GameSettings.Fullscreen);
        Set(vsyncToggle, GameSettings.VSync);
        Set(particlesToggle, GameSettings.Particles);
        Set(damageFlashToggle, GameSettings.DamageFlash);

        // Com VSync ligado o limite de FPS não vale, então o dropdown fica desativado.
        if (frameRateDropdown != null)
        {
            frameRateDropdown.interactable = !GameSettings.VSync;
            int index = System.Array.IndexOf(FrameRates, GameSettings.TargetFrameRate);
            frameRateDropdown.SetValueWithoutNotify(index >= 0 ? index : 1);
        }

        if (resolutionDropdown != null && resolutions.Count > 0)
        {
            Vector2Int current = GameSettings.ResolutionWidth > 0
                ? new Vector2Int(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight)
                : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);

            int index = resolutions.IndexOf(current);
            resolutionDropdown.SetValueWithoutNotify(index >= 0 ? index : resolutions.Count - 1);
        }

        if (qualityDropdown != null)
        {
            int level = GameSettings.QualityLevel >= 0 ? GameSettings.QualityLevel : QualitySettings.GetQualityLevel();
            qualityDropdown.SetValueWithoutNotify(level);
        }
    }

    private static void Set(Slider slider, TMP_Text label, float value)
    {
        if (slider != null)
            slider.SetValueWithoutNotify(value);

        if (label != null)
            label.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private static void Set(Toggle toggle, bool value)
    {
        if (toggle != null)
            toggle.SetIsOnWithoutNotify(value);
    }

    #endregion
}
