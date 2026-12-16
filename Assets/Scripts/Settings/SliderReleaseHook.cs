using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Avisa quando o jogador solta um slider (usado para tocar o som de teste do volume).</summary>
public class SliderReleaseHook : MonoBehaviour, IPointerUpHandler
{
    public Action OnReleased;

    public void OnPointerUp(PointerEventData eventData)
    {
        OnReleased?.Invoke();
    }
}
