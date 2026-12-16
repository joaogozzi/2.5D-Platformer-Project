using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Criado automaticamente pelo UIButtonSounds em cada botão.</summary>
public class UIButtonSoundHook : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler, ISubmitHandler
{
    private UIButtonSounds owner;
    private Selectable selectable;

    public void Setup(UIButtonSounds sounds)
    {
        owner = sounds;
        selectable = GetComponent<Selectable>();
    }

    private bool CanPlay => owner != null && selectable != null && selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CanPlay) owner.PlayHover();
    }

    // Seleção pelo teclado/controle também faz o som de hover.
    public void OnSelect(BaseEventData eventData)
    {
        if (CanPlay && !(eventData is PointerEventData)) owner.PlayHover();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (CanPlay) owner.PlayClick();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (CanPlay) owner.PlayClick();
    }
}
