using System;
using UnityEngine;

/// <summary>
/// Todas as opções do jogo, salvas no PlayerPrefs e aplicadas automaticamente
/// quando o jogo abre (antes da primeira cena).
///
/// Para mudar por código:  GameSettings.SetMusicVolume(0.5f);
/// Para salvar no disco:    GameSettings.Save();   (o SettingsMenu já faz isso)
/// O menu de opções é o SettingsMenu.cs.
/// </summary>
public static class GameSettings
{
    #region Defaults

    public const float DefaultMasterVolume = 1f;
    public const float DefaultMusicVolume = 0.7f;
    public const float DefaultSfxVolume = 1f;
    public const float DefaultUIVolume = 0.8f;
    public const int DefaultFrameRate = 60;

    #endregion

    #region Values

    // Áudio (0 a 1)
    public static float MasterVolume { get; private set; } = DefaultMasterVolume;
    public static float MusicVolume { get; private set; } = DefaultMusicVolume;
    public static float SfxVolume { get; private set; } = DefaultSfxVolume;
    public static float UIVolume { get; private set; } = DefaultUIVolume;
    public static bool Muted { get; private set; }

    // Vídeo
    public static bool Fullscreen { get; private set; } = true;
    public static int ResolutionWidth { get; private set; }   // 0 = resolução do monitor
    public static int ResolutionHeight { get; private set; }
    public static bool VSync { get; private set; } = true;
    public static int TargetFrameRate { get; private set; } = DefaultFrameRate; // -1 = sem limite
    public static int QualityLevel { get; private set; } = -1;                   // -1 = padrão do projeto

    // Gameplay / acessibilidade
    public static float ScreenShake { get; private set; } = 1f;   // 0 = desligado
    public static bool Particles { get; private set; } = true;
    public static bool DamageFlash { get; private set; } = true;

    /// <summary>Disparado sempre que qualquer opção muda (o SettingsMenu usa para se atualizar).</summary>
    public static event Action OnChanged;

    #endregion

    #region Keys

    private const string Prefix = "settings.";
    private const string KeyMaster = Prefix + "masterVolume";
    private const string KeyMusic = Prefix + "musicVolume";
    private const string KeySfx = Prefix + "sfxVolume";
    private const string KeyUI = Prefix + "uiVolume";
    private const string KeyMuted = Prefix + "muted";
    private const string KeyFullscreen = Prefix + "fullscreen";
    private const string KeyWidth = Prefix + "resolutionWidth";
    private const string KeyHeight = Prefix + "resolutionHeight";
    private const string KeyVSync = Prefix + "vsync";
    private const string KeyFrameRate = Prefix + "frameRate";
    private const string KeyQuality = Prefix + "quality";
    private const string KeyShake = Prefix + "screenShake";
    private const string KeyParticles = Prefix + "particles";
    private const string KeyFlash = Prefix + "damageFlash";

    #endregion

    #region Load / Save

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Load();
        ApplyAll();
    }

    public static void Load()
    {
        MasterVolume = PlayerPrefs.GetFloat(KeyMaster, DefaultMasterVolume);
        MusicVolume = PlayerPrefs.GetFloat(KeyMusic, DefaultMusicVolume);
        SfxVolume = PlayerPrefs.GetFloat(KeySfx, DefaultSfxVolume);
        UIVolume = PlayerPrefs.GetFloat(KeyUI, DefaultUIVolume);
        Muted = PlayerPrefs.GetInt(KeyMuted, 0) == 1;

        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
        ResolutionWidth = PlayerPrefs.GetInt(KeyWidth, 0);
        ResolutionHeight = PlayerPrefs.GetInt(KeyHeight, 0);
        VSync = PlayerPrefs.GetInt(KeyVSync, 1) == 1;
        TargetFrameRate = PlayerPrefs.GetInt(KeyFrameRate, DefaultFrameRate);
        QualityLevel = PlayerPrefs.GetInt(KeyQuality, -1);

        ScreenShake = PlayerPrefs.GetFloat(KeyShake, 1f);
        Particles = PlayerPrefs.GetInt(KeyParticles, 1) == 1;
        DamageFlash = PlayerPrefs.GetInt(KeyFlash, 1) == 1;
    }

    /// <summary>Grava tudo no disco. Os setters já guardam na memória; isto só persiste.</summary>
    public static void Save()
    {
        PlayerPrefs.SetFloat(KeyMaster, MasterVolume);
        PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
        PlayerPrefs.SetFloat(KeySfx, SfxVolume);
        PlayerPrefs.SetFloat(KeyUI, UIVolume);
        PlayerPrefs.SetInt(KeyMuted, Muted ? 1 : 0);

        PlayerPrefs.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(KeyWidth, ResolutionWidth);
        PlayerPrefs.SetInt(KeyHeight, ResolutionHeight);
        PlayerPrefs.SetInt(KeyVSync, VSync ? 1 : 0);
        PlayerPrefs.SetInt(KeyFrameRate, TargetFrameRate);
        PlayerPrefs.SetInt(KeyQuality, QualityLevel);

        PlayerPrefs.SetFloat(KeyShake, ScreenShake);
        PlayerPrefs.SetInt(KeyParticles, Particles ? 1 : 0);
        PlayerPrefs.SetInt(KeyFlash, DamageFlash ? 1 : 0);

        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        MasterVolume = DefaultMasterVolume;
        MusicVolume = DefaultMusicVolume;
        SfxVolume = DefaultSfxVolume;
        UIVolume = DefaultUIVolume;
        Muted = false;

        Fullscreen = true;
        ResolutionWidth = 0;
        ResolutionHeight = 0;
        VSync = true;
        TargetFrameRate = DefaultFrameRate;
        QualityLevel = -1;

        ScreenShake = 1f;
        Particles = true;
        DamageFlash = true;

        ApplyAll();
        Save();
        OnChanged?.Invoke();
    }

    #endregion

    #region Setters

    public static void SetMasterVolume(float value) { MasterVolume = Mathf.Clamp01(value); AudioChanged(); }
    public static void SetMusicVolume(float value) { MusicVolume = Mathf.Clamp01(value); AudioChanged(); }
    public static void SetSfxVolume(float value) { SfxVolume = Mathf.Clamp01(value); AudioChanged(); }
    public static void SetUIVolume(float value) { UIVolume = Mathf.Clamp01(value); AudioChanged(); }
    public static void SetMuted(bool value) { Muted = value; AudioChanged(); }

    public static void SetFullscreen(bool value) { Fullscreen = value; DisplayChanged(); }

    public static void SetResolution(int width, int height)
    {
        ResolutionWidth = Mathf.Max(0, width);
        ResolutionHeight = Mathf.Max(0, height);
        DisplayChanged();
    }

    public static void SetVSync(bool value) { VSync = value; DisplayChanged(); }
    public static void SetTargetFrameRate(int fps) { TargetFrameRate = fps <= 0 ? -1 : fps; DisplayChanged(); }

    public static void SetQualityLevel(int level)
    {
        QualityLevel = Mathf.Clamp(level, -1, QualitySettings.names.Length - 1);
        DisplayChanged();
    }

    public static void SetScreenShake(float value) { ScreenShake = Mathf.Clamp01(value); GameplayChanged(); }
    public static void SetParticles(bool value) { Particles = value; GameplayChanged(); }
    public static void SetDamageFlash(bool value) { DamageFlash = value; GameplayChanged(); }

    private static void AudioChanged() { ApplyAudio(); OnChanged?.Invoke(); }
    private static void DisplayChanged() { ApplyDisplay(); OnChanged?.Invoke(); }
    private static void GameplayChanged() { ApplyGameplay(); OnChanged?.Invoke(); }

    #endregion

    #region Apply

    public static void ApplyAll()
    {
        ApplyAudio();
        ApplyDisplay();
        ApplyGameplay();
    }

    private static void ApplyAudio()
    {
        // O AudioManager lê os valores daqui quando é criado; se já existe, atualiza agora.
        AudioManager.RefreshVolumes();
    }

    private static void ApplyDisplay()
    {
        if (QualityLevel >= 0 && QualityLevel < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != QualityLevel)
            QualitySettings.SetQualityLevel(QualityLevel, true);

        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : TargetFrameRate;

#if !UNITY_EDITOR
        // Resolução e tela cheia só fazem sentido no jogo compilado.
        int width = ResolutionWidth > 0 ? ResolutionWidth : Screen.currentResolution.width;
        int height = ResolutionHeight > 0 ? ResolutionHeight : Screen.currentResolution.height;
        FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode)
            Screen.SetResolution(width, height, mode);
#endif
    }

    private static void ApplyGameplay()
    {
        CameraShake.Enabled = ScreenShake > 0f;
        CameraShake.Intensity = ScreenShake;
        ParticleFX.Enabled = Particles;
        global::DamageFlash.Enabled = DamageFlash;
    }

    #endregion
}
