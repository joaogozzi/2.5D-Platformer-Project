using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Coloque no Canvas (ou num painel): todos os botões, toggles, sliders e dropdowns
/// dentro dele ganham som de clique e de hover. Funciona com o jogo pausado.
/// </summary>
public class UIButtonSounds : MonoBehaviour
{
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip hoverSound;
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    private void Start()
    {
        foreach (Selectable selectable in GetComponentsInChildren<Selectable>(true))
        {
            UIButtonSoundHook hook = selectable.GetComponent<UIButtonSoundHook>();

            if (hook == null)
                hook = selectable.gameObject.AddComponent<UIButtonSoundHook>();

            hook.Setup(this);
        }
    }

    public void PlayClick() => AudioManager.PlayUI(clickSound, volume);
    public void PlayHover() => AudioManager.PlayUI(hoverSound, volume * 0.6f);
}
