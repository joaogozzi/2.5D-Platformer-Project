using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Central de áudio do jogo (música, efeitos e UI).
///
/// Não precisa estar na cena: é criado sozinho na primeira vez que alguém toca um som,
/// e sobrevive entre cenas. Se quiser configurar na mão, coloque um "Audio Manager" na cena.
///
/// Mixer: procura "Resources/Audio/GameAudioMixer" (criado por
/// Tools > Cardboard Spire > Audio > Create Audio Mixer) com os grupos Music, SFX e UI
/// e os parâmetros expostos MasterVolume, MusicVolume, SFXVolume e UIVolume.
/// Sem mixer, o volume é aplicado direto nos AudioSources (funciona igual).
///
/// Uso nos scripts:
///     AudioManager.PlaySFX(jumpSound);                 // toca pelo Audio Manager
///     AudioManager.PlaySFX(jumpSound, audioSource);    // toca pelo AudioSource do objeto
///     AudioManager.PlayMusic(bossMusic);
/// </summary>
[DefaultExecutionOrder(-100)]
public class AudioManager : MonoBehaviour
{
    public const string MasterParameter = "MasterVolume";
    public const string MusicParameter = "MusicVolume";
    public const string SfxParameter = "SFXVolume";
    public const string UIParameter = "UIVolume";

    private const string MixerResource = "Audio/GameAudioMixer";

    [Header("Mixer (opcional)")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [Header("Settings")]
    [SerializeField] private int sfxVoices = 16;
    [SerializeField] private float defaultMusicFade = 1f;
    [Tooltip("Volume da música enquanto o jogo está pausado (0-1).")]
    [SerializeField] private float pausedMusicVolume = 0.4f;

    private static AudioManager instance;
    private static bool quitting;

    private readonly AudioSource[] musicSources = new AudioSource[2];
    private readonly float[] musicFade = new float[2];
    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private readonly List<AudioSource> loopSources = new List<AudioSource>();
    private AudioSource uiSource;
    private int activeMusic;
    private int nextVoice;
    private Coroutine musicRoutine;
    private AudioClip sceneMusic;
    private bool paused;
    private bool warnedMissingParameter;

    // Volume por categoria quando NÃO existe mixer (com mixer fica 1 e o mixer cuida).
    private float musicFactor = 1f;
    private float sfxFactor = 1f;
    private float uiFactor = 1f;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                instance = FindFirstObjectByType<AudioManager>();

                if (instance == null)
                    instance = new GameObject("Audio Manager").AddComponent<AudioManager>();
            }

            return instance;
        }
    }

    public static bool Exists => instance != null;
    public AudioMixer Mixer => mixer;
    public AudioMixerGroup SfxGroup => sfxGroup;

    #region Unity

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        LoadMixer();
        CreateSources();
        ApplyVolumes();
    }

    // O Unity ignora AudioMixer.SetFloat no Awake; aplicamos de novo aqui.
    private void Start()
    {
        ApplyVolumes();
    }

    private void OnApplicationQuit()
    {
        quitting = true;
        GameSettings.Save();
    }

    #endregion

    #region Static API

    /// <summary>Toca um efeito. Se "source" for passado, toca por ele (e o liga ao grupo SFX do mixer).</summary>
    public static void PlaySFX(AudioClip clip, AudioSource source = null, float volume = 1f, float pitchVariation = 0.05f)
    {
        if (clip == null || Instance == null)
            return;

        if (source != null)
        {
            instance.PlayOnSource(clip, source, volume, pitchVariation);
            return;
        }

        instance.PlayPooled(clip, volume, pitchVariation);
    }

    /// <summary>Toca um som de interface (botões, pause). Funciona com o jogo pausado.</summary>
    public static void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null || Instance == null)
            return;

        instance.uiSource.PlayOneShot(clip, volume * instance.uiFactor);
    }

    /// <summary>Troca a música com fade. Passar a mesma música que já toca não faz nada.</summary>
    public static void PlayMusic(AudioClip clip, float fadeTime = -1f)
    {
        if (Instance == null)
            return;

        instance.CrossfadeTo(clip, fadeTime < 0f ? instance.defaultMusicFade : fadeTime);
    }

    public static void StopMusic(float fadeTime = -1f)
    {
        if (Instance == null)
            return;

        instance.CrossfadeTo(null, fadeTime < 0f ? instance.defaultMusicFade : fadeTime);
    }

    /// <summary>Define a música "normal" da cena (usada para voltar depois do boss, por exemplo).</summary>
    public static void SetSceneMusic(AudioClip clip, bool playNow = true)
    {
        if (Instance == null)
            return;

        instance.sceneMusic = clip;

        if (playNow)
            PlayMusic(clip);
    }

    public static void RestoreSceneMusic(float fadeTime = -1f)
    {
        if (Instance == null)
            return;

        PlayMusic(instance.sceneMusic, fadeTime);
    }

    /// <summary>Começa um som em loop (ex.: raspar na parede). Guarde o retorno para chamar StopLoop.</summary>
    public static AudioSource StartLoop(AudioClip clip, float volume = 1f)
    {
        if (clip == null || Instance == null)
            return null;

        AudioSource source = instance.GetLoopSource();
        source.clip = clip;
        source.volume = volume * instance.sfxFactor;
        source.pitch = 1f;
        source.Play();

        if (instance.paused)
            source.Pause();

        return source;
    }

    public static void StopLoop(AudioSource loop)
    {
        if (loop != null)
            loop.Stop();
    }

    /// <summary>Chamado pelo PauseController: pausa efeitos e abaixa a música.</summary>
    public static void SetPaused(bool value)
    {
        if (Instance == null)
            return;

        instance.paused = value;

        foreach (AudioSource source in instance.sfxPool)
        {
            if (value) source.Pause(); else source.UnPause();
        }

        foreach (AudioSource source in instance.loopSources)
        {
            if (value) source.Pause(); else source.UnPause();
        }

        instance.UpdateMusicVolumes();
    }

    /// <summary>Reaplica os volumes do GameSettings (chamado quando as opções mudam).</summary>
    public static void RefreshVolumes()
    {
        if (instance != null)
            instance.ApplyVolumes();
    }

    #endregion

    #region Internals

    private void LoadMixer()
    {
        if (mixer == null)
            mixer = Resources.Load<AudioMixer>(MixerResource);

        if (mixer == null)
            return;

        if (musicGroup == null) musicGroup = FindGroup("Music");
        if (sfxGroup == null) sfxGroup = FindGroup("SFX");
        if (uiGroup == null) uiGroup = FindGroup("UI");
    }

    private AudioMixerGroup FindGroup(string groupName)
    {
        AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);

        foreach (AudioMixerGroup group in groups)
        {
            if (group.name == groupName)
                return group;
        }

        return groups.Length > 0 ? groups[0] : null;
    }

    private void CreateSources()
    {
        for (int i = 0; i < musicSources.Length; i++)
        {
            musicSources[i] = NewSource($"Music {i + 1}", musicGroup);
            musicSources[i].loop = true;
            musicSources[i].ignoreListenerPause = true;
            musicFade[i] = 0f;
        }

        for (int i = 0; i < Mathf.Max(1, sfxVoices); i++)
            sfxPool.Add(NewSource($"SFX {i + 1}", sfxGroup));

        uiSource = NewSource("UI", uiGroup);
        uiSource.ignoreListenerPause = true;
    }

    private AudioSource NewSource(string sourceName, AudioMixerGroup group)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = group;
        return source;
    }

    private void PlayOnSource(AudioClip clip, AudioSource source, float volume, float pitchVariation)
    {
        // AudioSource do objeto sem grupo: manda para o SFX do mixer, assim o volume funciona.
        if (source.outputAudioMixerGroup == null && sfxGroup != null)
            source.outputAudioMixerGroup = sfxGroup;

        float factor = source.outputAudioMixerGroup != null ? 1f : sfxFactor;

        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.PlayOneShot(clip, volume * factor);
    }

    private void PlayPooled(AudioClip clip, float volume, float pitchVariation)
    {
        // Procura uma voz livre; se todas estiverem ocupadas, usa a mais antiga.
        AudioSource source = null;

        for (int i = 0; i < sfxPool.Count; i++)
        {
            AudioSource candidate = sfxPool[(nextVoice + i) % sfxPool.Count];

            if (!candidate.isPlaying)
            {
                source = candidate;
                break;
            }
        }

        if (source == null)
            source = sfxPool[nextVoice];

        nextVoice = (sfxPool.IndexOf(source) + 1) % sfxPool.Count;

        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * sfxFactor;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.Play();
    }

    private AudioSource GetLoopSource()
    {
        foreach (AudioSource source in loopSources)
        {
            if (!source.isPlaying && source.time <= 0f)
                return source;
        }

        AudioSource created = NewSource($"Loop {loopSources.Count + 1}", sfxGroup);
        created.loop = true;
        loopSources.Add(created);
        return created;
    }

    private void CrossfadeTo(AudioClip clip, float fadeTime)
    {
        AudioSource current = musicSources[activeMusic];

        if (clip != null && current.clip == clip && current.isPlaying)
            return;

        if (musicRoutine != null)
            StopCoroutine(musicRoutine);

        musicRoutine = StartCoroutine(Crossfade(clip, Mathf.Max(0f, fadeTime)));
    }

    private IEnumerator Crossfade(AudioClip clip, float fadeTime)
    {
        int from = activeMusic;
        int to = 1 - activeMusic;

        if (clip != null)
        {
            musicSources[to].clip = clip;
            musicSources[to].time = 0f;
            musicSources[to].Play();
            activeMusic = to;
        }

        float startFrom = musicFade[from];
        float startTo = musicFade[to];
        float elapsed = 0f;

        while (elapsed < fadeTime)
        {
            float t = elapsed / fadeTime;
            musicFade[from] = Mathf.Lerp(startFrom, 0f, t);

            if (clip != null)
                musicFade[to] = Mathf.Lerp(startTo, 1f, t);

            UpdateMusicVolumes();

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        musicFade[from] = 0f;
        musicSources[from].Stop();

        if (clip != null)
            musicFade[to] = 1f;

        UpdateMusicVolumes();
        musicRoutine = null;
    }

    private void UpdateMusicVolumes()
    {
        float pauseFactor = paused ? pausedMusicVolume : 1f;

        for (int i = 0; i < musicSources.Length; i++)
        {
            if (musicSources[i] != null)
                musicSources[i].volume = musicFade[i] * musicFactor * pauseFactor;
        }
    }

    private void ApplyVolumes()
    {
        float master = GameSettings.Muted ? 0f : GameSettings.MasterVolume;

        bool mixerOk = mixer != null
            && SetMixerVolume(MasterParameter, master)
            & SetMixerVolume(MusicParameter, GameSettings.MusicVolume)
            & SetMixerVolume(SfxParameter, GameSettings.SfxVolume)
            & SetMixerVolume(UIParameter, GameSettings.UIVolume);

        if (mixer != null && !mixerOk && !warnedMissingParameter)
        {
            warnedMissingParameter = true;
            Debug.LogWarning($"AudioManager: o mixer '{mixer.name}' não tem os parâmetros expostos " +
                $"{MasterParameter}, {MusicParameter}, {SfxParameter} e {UIParameter}. Usando volume direto nos AudioSources.");
        }

        if (mixerOk)
        {
            musicFactor = sfxFactor = uiFactor = 1f;
        }
        else
        {
            musicFactor = master * GameSettings.MusicVolume;
            sfxFactor = master * GameSettings.SfxVolume;
            uiFactor = master * GameSettings.UIVolume;
        }

        UpdateMusicVolumes();
    }

    private bool SetMixerVolume(string parameter, float linear)
    {
        float decibels = linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        return mixer.SetFloat(parameter, decibels);
    }

    #endregion
}
