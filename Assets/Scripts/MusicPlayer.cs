using UnityEngine;
using UnityEngine.InputSystem;

public class MusicPlayer : MonoBehaviour
{
    public float interactDistance = 2.5f;
    public AudioClip[] tracks;
    public string[] trackTitles;

    private AudioSource audioSource;
    private Animation anim;
    private int currentTrack = -1;
    private bool lookingAtPlayer;
    private bool wasPlaying;
    private float messageTimer;
    private string message = "";

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1.5f;
        audioSource.maxDistance = 8f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.loop = false;
        audioSource.playOnAwake = false;

        anim = GetComponent<Animation>();
    }

    void Update()
    {
        // No gramophone in a dream.
        if (GameState.IsDreaming) { lookingAtPlayer = false; return; }

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        lookingAtPlayer = Physics.Raycast(ray, out RaycastHit hit, interactDistance)
            && hit.collider.GetComponentInParent<MusicPlayer>() == this;

        if (messageTimer > 0f) messageTimer -= Time.deltaTime;

        if (lookingAtPlayer && !GameState.IsUIOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            NextTrack();
        }

        // Auto-advance when a record finishes on its own, so the room doesn't fall silent.
        if (wasPlaying && !audioSource.isPlaying)
        {
            NextTrack();
        }
        wasPlaying = audioSource.isPlaying;
    }

    // Called when going to sleep -- the gramophone, record and all, has no place in the dream.
    public void StopForSleep()
    {
        audioSource.Stop();
        if (anim != null) anim.Stop();

        // Update() stops ticking messageTimer down the instant GameState.IsDreaming flips on
        // (it returns early, before that line runs at all), so a "Now playing" message that
        // was still up when sleep started would otherwise freeze on screen for the whole dream.
        messageTimer = 0f;
        message = "";
    }

    void NextTrack()
    {
        if (tracks == null || tracks.Length == 0) return;

        currentTrack = (currentTrack + 1) % tracks.Length;
        // Anna and he used to play these. The music steadies him, a little.
        StoryStateManager.Instance?.ChangeComposure(3f);
        AudioManager.PlayAt("metal_click", transform.position, 0.5f, 1f, 6f, 1.3f);
        audioSource.clip = tracks[currentTrack];
        audioSource.Play();

        if (anim != null && anim.GetClip("Play") != null)
        {
            anim.Stop();
            anim.Play("Play");
        }

        string title = (trackTitles != null && currentTrack < trackTitles.Length) ? trackTitles[currentTrack] : tracks[currentTrack].name;
        message = $"Now playing: {title}";
        messageTimer = 3.5f;
    }

    void OnGUI()
    {
        if (GameState.IsDreaming) return; // no gramophone in a dream -- see Update()

        if (lookingAtPlayer && !GameState.IsUIOpen)
        {
            string hint = currentTrack < 0 ? "Click to wind the gramophone" : "Click to change the record";
            GUI.Label(new Rect(Screen.width / 2 - 160, Screen.height - 45, 320, 30), hint, PaperUtil.PromptStyle());
        }
        else if (messageTimer > 0f)
        {
            GUI.Label(new Rect(Screen.width / 2 - 220, Screen.height - 45, 440, 30), message, PaperUtil.PromptStyle());
        }
    }
}
