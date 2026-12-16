using UnityEngine;

/// <summary>
/// HUD do gameplay. A vida do player é mostrada pelos corações (HeartsDisplay);
/// este script só liga o PlayerHealth da cena aos corações.
/// Se os campos ficarem vazios, ele procura sozinho (corações nos filhos, player pela tag).
/// </summary>
public class GameplayInterface : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private HeartsDisplay heartsDisplay;

    private void Start()
    {
        if (heartsDisplay == null)
            heartsDisplay = GetComponentInChildren<HeartsDisplay>(true);

        if (heartsDisplay == null)
        {
            Debug.LogWarning($"{name}: nenhum HeartsDisplay encontrado no HUD.", this);
            return;
        }

        // Sem player definido aqui, o HeartsDisplay encontra o player pela tag.
        if (playerHealth != null)
            heartsDisplay.SetPlayer(playerHealth);
    }
}
