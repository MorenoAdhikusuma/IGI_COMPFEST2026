using UnityEngine;

public class HitFeedback : MonoBehaviour
{
    [Header("Flash")]
    public HitFlash hitFlash;

    [Header("Hit Stop")]
    public float hitStopDuration = 0.12f;
    public float hitStopTimeScale = 0.1f;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip[] hitSounds;

    [Header("Particle")]
    public GameObject hitParticlePrefab;

    public void PlayHitFeedback(Vector3 hitPoint)
    {
        if (hitFlash != null)
        {
            hitFlash.Flash();
        }

        HitStopManager.Trigger(hitStopDuration, hitStopTimeScale);
        CameraManager.Shake();

        if (audioSource != null && hitSounds.Length > 0)
        {
            AudioClip clip = hitSounds[Random.Range(0, hitSounds.Length)];
            audioSource.PlayOneShot(clip);
        }

        if (hitParticlePrefab != null)
        {
            Instantiate(hitParticlePrefab, hitPoint, Quaternion.identity);
        }
    }
}
