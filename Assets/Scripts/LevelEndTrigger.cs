using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LevelEndTrigger : MonoBehaviour
{
    [Header("Trigger")]
    [SerializeField] private string playerTag = "Player";

    [Header("UI")]
    [SerializeField] private GameObject endScreenPanel;

    private bool hasTriggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || !other.CompareTag(playerTag))
            return;

        hasTriggered = true;

        Time.timeScale = 0f;

        if (endScreenPanel != null)
            endScreenPanel.SetActive(true);
    }
}
