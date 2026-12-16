using UnityEngine;

/// <summary>
/// Animação simples por troca de sprites (sem Animator). Usada no feixe do boss.
/// Começa num frame aleatório para vários feixes não piscarem juntos.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 18f;
    [SerializeField] private bool randomStartFrame = true;

    private SpriteRenderer spriteRenderer;
    private float timer;
    private int index;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (frames != null && frames.Length > 0)
        {
            index = randomStartFrame ? Random.Range(0, frames.Length) : 0;
            spriteRenderer.sprite = frames[index];
        }
    }

    private void Update()
    {
        if (frames == null || frames.Length < 2 || framesPerSecond <= 0f)
            return;

        timer += Time.deltaTime;
        float frameTime = 1f / framesPerSecond;

        while (timer >= frameTime)
        {
            timer -= frameTime;
            index = (index + 1) % frames.Length;
            spriteRenderer.sprite = frames[index];
        }
    }
}
