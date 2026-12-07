using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundSFX : MonoBehaviour
{
    [SerializeField] private AudioClip[] footstepClip;
    [SerializeField] private float stepDistance = 2.0f;
    [SerializeField] private float minPitch = 0.92f;
    [SerializeField] private float maxPitch = 1.08f;
    [SerializeField] private float volume = 0.7f;

    private AudioSource audioSource;
    private Vector3 lastStepPosition;
    private float distance;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; 
        lastStepPosition = transform.position;
    }

    private void Update()
    {
        //Measure horizontal movement so jumping or falling doesn't spam steps
        Vector3 currentFlatPos = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 lastFlatPos = new Vector3(lastStepPosition.x, 0f, lastStepPosition.z);

        float moved = Vector3.Distance(currentFlatPos, lastFlatPos);
        distance += moved;
        lastStepPosition = transform.position;

        if (distance >= stepDistance)
        {
            PlayFootstep();
            distance = 0f;
        }
    }

    private void PlayFootstep()
    {
        if (footstepClip == null || footstepClip.Length == 0) return;

        AudioClip clip = footstepClip[Random.Range(0, footstepClip.Length)];
        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip, volume);
    }
}
