using System.Collections.Generic;
using UnityEngine;

/// <summary>Todos os efeitos de partícula do jogo. Cada um é um prefab em Resources/FX/FX_[Nome].</summary>
public enum ParticleEffect
{
    JumpDust,
    LandDust,
    DoubleJump,
    DashBurst,
    DashTrail,
    WallSlideDust,
    CardboardBurst,
    Sparkle,
    HeartPickup,
    AbilityPickup,
    BossHit,
    BossSlam,
    BossDefeat
}

/// <summary>
/// Toca um efeito em qualquer lugar, sem precisar de nada na cena:
///     ParticleFX.Play(ParticleEffect.LandDust, posicao);
/// Os prefabs ficam em Assets/Resources/FX (gerados por Tools > Cardboard Spire > Particles).
/// Pode abrir e ajustar os prefabs à vontade; o código só procura pelo nome.
/// O objeto se destrói sozinho quando as partículas acabam.
/// </summary>
public static class ParticleFX
{
    // Desliga todos os efeitos (ex.: opção de performance).
    public static bool Enabled = true;

    private static readonly Dictionary<ParticleEffect, GameObject> cache = new Dictionary<ParticleEffect, GameObject>();
    private static readonly HashSet<ParticleEffect> missing = new HashSet<ParticleEffect>();

    /// <param name="scale">Tamanho do efeito (1 = normal).</param>
    /// <param name="facing">1 = direita, -1 = esquerda (para efeitos com direção, como o dash).</param>
    public static GameObject Play(ParticleEffect effect, Vector3 position, float scale = 1f, float facing = 1f)
    {
        if (!Enabled)
            return null;

        GameObject prefab = GetPrefab(effect);

        if (prefab == null)
            return null;

        position.z = 0f;

        // Virar 180° no Y espelha formas e velocidades; o flip do renderer espelha o sprite.
        Quaternion rotation = facing < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

        GameObject instance = Object.Instantiate(prefab, position, rotation);

        if (!Mathf.Approximately(scale, 1f))
            instance.transform.localScale = prefab.transform.localScale * scale;

        float lifetime = 0f;

        foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = system.main;
            lifetime = Mathf.Max(lifetime, main.duration + main.startLifetime.constantMax);

            if (facing < 0f && system.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                particleRenderer.flip = new Vector3(1f - particleRenderer.flip.x, particleRenderer.flip.y, particleRenderer.flip.z);
        }

        Object.Destroy(instance, lifetime + 0.2f);
        return instance;
    }

    private static GameObject GetPrefab(ParticleEffect effect)
    {
        if (cache.TryGetValue(effect, out GameObject prefab) && prefab != null)
            return prefab;

        if (missing.Contains(effect))
            return null;

        prefab = Resources.Load<GameObject>("FX/FX_" + effect);

        if (prefab == null)
        {
            missing.Add(effect);
            Debug.LogWarning($"ParticleFX: prefab 'Resources/FX/FX_{effect}' não encontrado. Rode Tools > Cardboard Spire > Particles > Build Particle Prefabs.");
            return null;
        }

        cache[effect] = prefab;
        return prefab;
    }
}
