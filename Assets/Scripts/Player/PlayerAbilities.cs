using System;
using UnityEngine;

public enum PlayerAbility
{
    DoubleJump,
    WallJump,
    Dash
}

/// <summary>
/// Guarda quais habilidades o player já desbloqueou. Coloque no mesmo
/// GameObject do PlayerCharacterController. As habilidades são liberadas
/// pelo AbilityPickup durante o jogo; os bools abaixo aparecem no Inspector
/// para você testar qualquer trecho do nível (ou o boss) sem jogar tudo antes.
/// </summary>
public class PlayerAbilities : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private bool unlockAllOnStart = false;

    [Header("Unlocked")]
    [SerializeField] private bool hasDoubleJump;
    [SerializeField] private bool hasWallJump;
    [SerializeField] private bool hasDash;

    public event Action<PlayerAbility> OnAbilityUnlocked;

    private void Awake()
    {
        if (unlockAllOnStart)
        {
            hasDoubleJump = true;
            hasWallJump = true;
            hasDash = true;
        }
    }

    public bool Has(PlayerAbility ability)
    {
        switch (ability)
        {
            case PlayerAbility.DoubleJump: return hasDoubleJump;
            case PlayerAbility.WallJump: return hasWallJump;
            case PlayerAbility.Dash: return hasDash;
            default: return false;
        }
    }

    // Retorna true se a habilidade foi liberada agora (false se já estava).
    public bool Unlock(PlayerAbility ability)
    {
        if (Has(ability))
            return false;

        switch (ability)
        {
            case PlayerAbility.DoubleJump: hasDoubleJump = true; break;
            case PlayerAbility.WallJump: hasWallJump = true; break;
            case PlayerAbility.Dash: hasDash = true; break;
        }

        OnAbilityUnlocked?.Invoke(ability);

        return true;
    }
}
