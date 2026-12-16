using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Iluminação da arena do boss: acende quando a luta começa, escurece o resto do mundo,
/// pisca vermelho antes do raio e dá flashes nos golpes. Criado pelo
/// Tools > Cardboard Spire > Finish > Setup Lighting.
/// </summary>
public class BossArenaLights : MonoBehaviour
{
    [SerializeField] private WardenBoss boss;
    [SerializeField] private Light2D arenaLight;
    [SerializeField] private Light2D globalLight;

    [Header("Colors")]
    [SerializeField] private Color fightColor = new Color(1f, 0.75f, 0.55f);
    [SerializeField] private Color beamWarningColor = new Color(1f, 0.15f, 0.1f);
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private Color defeatColor = new Color(1f, 0.95f, 0.7f);

    [Header("Intensity")]
    [SerializeField] private float fightIntensity = 1.2f;
    [Tooltip("Multiplica a luz global durante a luta (deixa o resto mais escuro).")]
    [SerializeField] private float globalDuringFight = 0.65f;
    [SerializeField] private float fadeSpeed = 2f;

    private float globalBase = 1f;
    private float flashTime;
    private float flashDuration;
    private Color flashColor;
    private bool pulsing;
    private bool defeated;

    private void Start()
    {
        if (globalLight != null)
            globalBase = globalLight.intensity;

        if (boss != null)
        {
            boss.OnAnimationTrigger += HandleTrigger;
            boss.OnFightStarted += () => defeated = false;
        }

        if (arenaLight != null)
            arenaLight.intensity = 0f;
    }

    private void OnDestroy()
    {
        if (boss != null)
            boss.OnAnimationTrigger -= HandleTrigger;
    }

    private void HandleTrigger(string trigger)
    {
        switch (trigger)
        {
            case "BeamTell": Flash(beamWarningColor, 1f, true); break;
            case "Slam": Flash(hitColor, 0.15f, false); break;
            case "Hurt": Flash(hitColor, 0.12f, false); break;
            case "Roar": Flash(beamWarningColor, 0.6f, true); break;
            case "Defeat": defeated = true; Flash(defeatColor, 2f, false); break;
        }
    }

    private void Flash(Color color, float duration, bool pulse)
    {
        flashColor = color;
        flashDuration = duration;
        flashTime = duration;
        pulsing = pulse;
    }

    private void Update()
    {
        if (arenaLight == null)
            return;

        bool active = boss != null && (boss.IsFightActive || defeated);
        float dt = Time.unscaledDeltaTime;

        float target = active ? fightIntensity : 0f;
        Color color = fightColor;

        if (flashTime > 0f)
        {
            flashTime -= dt;
            float t = Mathf.Clamp01(flashTime / flashDuration);
            float amount = pulsing ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f) : t;
            color = Color.Lerp(fightColor, flashColor, amount);
            target += pulsing ? 0.6f * amount : 1.5f * t;
        }

        arenaLight.color = color;
        arenaLight.intensity = Mathf.MoveTowards(arenaLight.intensity, target, fadeSpeed * 4f * dt);

        if (globalLight != null)
        {
            float globalTarget = globalBase * (active && !defeated ? globalDuringFight : 1f);
            globalLight.intensity = Mathf.MoveTowards(globalLight.intensity, globalTarget, fadeSpeed * dt);
        }
    }
}
