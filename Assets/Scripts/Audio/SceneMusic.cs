using UnityEngine;

/// <summary>
/// Coloque em qualquer objeto da cena (ex.: Systems) para tocar a música da fase.
/// Também vira a música "padrão" para onde o jogo volta depois da luta do boss.
/// </summary>
public class SceneMusic : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField] private float fadeTime = 1.5f;

    private void Start()
    {
        if (music == null)
            return;

        AudioManager.SetSceneMusic(music, false);
        AudioManager.PlayMusic(music, fadeTime);
    }
}
