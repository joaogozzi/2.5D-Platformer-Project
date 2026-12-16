using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class AbilityPickup : MonoBehaviour
{
    [Header("Ability")]
    [SerializeField] private PlayerAbility ability;
    [SerializeField] private string playerTag = "Player";

    [Header("Feedback")]
    [SerializeField] private GameObject pickupEffect;
    [SerializeField] private GameObject promptObject;
    [SerializeField] private float promptDuration = 3f;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag(playerTag))
            return;

        if (!other.TryGetComponent(out PlayerAbilities abilities))
            return;

        collected = true;

        abilities.Unlock(ability);

        ParticleFX.Play(ParticleEffect.AbilityPickup, transform.position);
        AudioManager.PlaySFX(pickupSound, null, 1f, 0f);
        CameraShake.Shake(0.12f, 0.2f);

        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        StartCoroutine(CollectRoutine());
    }

    private IEnumerator CollectRoutine()
    {
        foreach (Renderer itemRenderer in GetComponentsInChildren<Renderer>())
        {
            itemRenderer.enabled = false;
        }

        GetComponent<Collider2D>().enabled = false;

        if (promptObject != null)
        {
            promptObject.SetActive(true);

            yield return new WaitForSecondsRealtime(promptDuration);

            promptObject.SetActive(false);
        }

        Destroy(gameObject);
    }
}