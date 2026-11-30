using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource sfxSource;

    [Header("UI and Radio SFX")]
    public AudioClip radioOpenClip;
    public AudioClip radioReplyClip;
    public AudioClip itemPickupClip;
    public AudioClip doorOpenClip;

    [Header("Puzzle and Level SFX")]
    public AudioClip valveTurnClip;
    public AudioClip puzzleErrorClip;
    public AudioClip puzzleSolvedClip;
    public AudioClip rebreatherClip;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void Awake()
    {
        // Ensure that only one instance of SoundManager exists.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Destroy duplicate instances.
            return;
        }

        Instance = this;

        if (sfxSource != null)
            sfxSource = gameObject.AddComponent<AudioSource>(); // Add an AudioSource component for sound effects if not already assigned.
    }

    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip, volume); // Play the provided sound effect clip once.
        }
    }

    public void PlayRadioOpen() => PlaySFX(radioOpenClip, 0.8f);
    public void PlayRadioReply() => PlaySFX(radioReplyClip, 0.8f);
    public void PlayItemPickup() => PlaySFX(itemPickupClip, 0.9f);
    public void PlayDoorOpen() => PlaySFX(doorOpenClip, 0.9f);
    public void PlayValveTurn() => PlaySFX(valveTurnClip, 0.9f);
    public void PlayPuzzleError() => PlaySFX(puzzleErrorClip, 1f);
    public void PlayPuzzleSolved() => PlaySFX(puzzleSolvedClip, 1f);
    public void PlayRebreather() => PlaySFX(rebreatherClip, 0.9f);
}
