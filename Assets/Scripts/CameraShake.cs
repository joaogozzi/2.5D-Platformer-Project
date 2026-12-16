using UnityEngine;

/// <summary>
/// Tremor de câmera global. Qualquer script pode chamar:
///     CameraShake.Shake(0.25f, 0.2f);
/// O CameraFollow aplica o deslocamento por cima da posição que ele já calcula,
/// então o tremor nunca atrapalha o "seguir o player".
/// Usa tempo real (unscaled), então funciona mesmo durante slow motion.
/// </summary>
public static class CameraShake
{
    // Desliga todos os tremores (ex.: opção de acessibilidade no menu).
    public static bool Enabled = true;

    // Multiplicador vindo das opções (0 a 1).
    public static float Intensity = 1f;

    private static float strength;
    private static float duration;
    private static float timeLeft;
    private static float seed;

    /// <param name="amount">Distância máxima do tremor, em unidades do mundo (0.1 = leve, 0.5 = forte).</param>
    /// <param name="time">Quanto tempo dura, em segundos.</param>
    public static void Shake(float amount, float time)
    {
        if (!Enabled || amount <= 0f || time <= 0f)
            return;

        amount *= Mathf.Clamp01(Intensity);

        // Um tremor fraco não corta um forte que já está acontecendo.
        float currentAmount = duration > 0f ? strength * (timeLeft / duration) : 0f;

        if (amount < currentAmount)
            return;

        strength = amount;
        duration = time;
        timeLeft = time;
        seed = Random.Range(0f, 100f);
    }

    public static void Stop()
    {
        timeLeft = 0f;
    }

    /// <summary>Chamado pelo CameraFollow todo LateUpdate. Devolve o deslocamento atual.</summary>
    public static Vector3 Tick(float deltaTime)
    {
        if (timeLeft <= 0f)
            return Vector3.zero;

        timeLeft = Mathf.Max(timeLeft - deltaTime, 0f);

        // Some suavemente (curva quadrática) em vez de parar de uma vez.
        float t = timeLeft / duration;
        float amount = strength * t * t;

        float time = Time.unscaledTime * 25f;
        float x = Mathf.PerlinNoise(seed, time) * 2f - 1f;
        float y = Mathf.PerlinNoise(seed + 37.1f, time) * 2f - 1f;

        return new Vector3(x, y, 0f) * amount;
    }
}
