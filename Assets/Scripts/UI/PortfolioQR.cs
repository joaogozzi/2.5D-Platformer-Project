using UnityEngine;

public class PortfolioQR : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    private GameObject Panel => panel != null ? panel : gameObject;

    public void Show()
    {
        Panel.SetActive(true);
    }

    public void Hide()
    {
        Panel.SetActive(false);
    }
}