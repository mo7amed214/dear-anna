using UnityEngine;

// A sound that belongs to a place: the wall clock ticking, wind at the window, the
// dream's whispering behind a door. Either loops a clip from Resources/SFX in 3D, or
// repeats a short one at an interval (a tick, a drip). Environmental storytelling by ear.
public class AmbientEmitter : MonoBehaviour
{
    public string clip = "clock_tick";
    public bool loop;
    public float interval = 1f;           // for repeating one-shots
    public float volume = 0.4f;
    public float minDistance = 1f;
    public float maxDistance = 9f;
    public bool onlyWhenDreaming, onlyWhenAwake;

    private AudioSource src;
    private float timer;

    void Start()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.playOnAwake = false;
        src.clip = AudioManager.Clip(clip);
        src.loop = loop;
        src.volume = volume;
    }

    void Update()
    {
        bool active = !(onlyWhenDreaming && !GameState.IsDreaming) && !(onlyWhenAwake && GameState.IsDreaming);
        if (loop)
        {
            if (active && !src.isPlaying && src.clip != null) { src.time = Random.Range(0f, src.clip.length * 0.5f); src.Play(); }
            else if (!active && src.isPlaying) src.Stop();
            return;
        }
        if (!active) return;
        timer -= Time.deltaTime;
        if (timer <= 0f && src.clip != null)
        {
            src.pitch = Random.Range(0.97f, 1.03f);
            src.PlayOneShot(src.clip, volume);
            timer = interval;
        }
    }
}
