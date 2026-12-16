using UnityEngine;

/// <summary>
/// Espinhos que sobem e descem em ciclo (o chão da fase 2 do boss, ou
/// armadilhas do nível). O dano vem de um SpikeTrap no mesmo objeto do
/// Hazard Collider; este script só liga/desliga o collider e o visual.
///
/// Desligar o componente (enabled = false) abaixa os espinhos e para o ciclo,
/// é assim que o boss controla o chão de espinhos.
/// </summary>
public class TimedHazard : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private Collider2D hazardCollider;
    [SerializeField] private GameObject hazardVisual;
    [SerializeField] private GameObject warningVisual;

    [Header("Timing")]
    [SerializeField] private float upDuration = 3f;
    [SerializeField] private float downDuration = 2f;
    [SerializeField] private float warningDuration = 0.5f;
    [SerializeField] private bool startUp = false;

    private float timer;
    private bool isUp;

    public bool IsUp => isUp;

    // Awake roda mesmo com o componente desligado, então os espinhos
    // começam abaixados mesmo que o boss só ligue isto na fase 2.
    private void Awake()
    {
        SetUp(false);
    }

    private void OnEnable()
    {
        SetUp(startUp);
        timer = startUp ? upDuration : downDuration;
    }

    private void OnDisable()
    {
        SetUp(false);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (!isUp && timer <= warningDuration && warningVisual != null && !warningVisual.activeSelf)
            warningVisual.SetActive(true);

        if (timer <= 0f)
        {
            SetUp(!isUp);
            timer = isUp ? upDuration : downDuration;
        }
    }

    private void SetUp(bool up)
    {
        isUp = up;

        if (hazardCollider != null)
            hazardCollider.enabled = up;

        if (hazardVisual != null)
            hazardVisual.SetActive(up);

        if (warningVisual != null)
            warningVisual.SetActive(false);
    }
}
