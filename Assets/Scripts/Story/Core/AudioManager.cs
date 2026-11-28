using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Every sound effect in the game goes through here. Clips live in Resources/SFX and are
// asked for by name ("book_open", "door_slam"), so no scene object needs a clip wired in
// and a sound can be swapped by replacing one file.
//
// Three kinds of playback:
//   Play       -- a 2D one-shot (UI, the player's own body: gasp, footsteps, pen)
//   PlayAt     -- a positioned one-shot in the world (a door, a lamp dying behind you)
//   SetAmbience-- a named looping bed ("room", "dread", "heart") that crossfades in and out
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioSource> beds = new Dictionary<string, AudioSource>();
    private readonly Dictionary<string, Coroutine> bedFades = new Dictionary<string, Coroutine>();
    private AudioSource oneShot;

    [Range(0f, 1f)] public float masterSfx = 1f;

    void Awake()
    {
        Instance = this;
        oneShot = gameObject.AddComponent<AudioSource>();
        oneShot.playOnAwake = false;
        oneShot.spatialBlend = 0f;
    }

    public static AudioClip Clip(string name)
    {
        if (Instance == null || string.IsNullOrEmpty(name)) return null;
        if (!Instance.cache.TryGetValue(name, out var c))
        {
            c = Resources.Load<AudioClip>("SFX/" + name);
            Instance.cache[name] = c;
            if (c == null) Debug.LogWarning("[AudioManager] Missing SFX: " + name);
        }
        return c;
    }

    public static void Play(string name, float volume = 1f, float pitch = 1f)
    {
        var c = Clip(name);
        if (c == null) return;
        Instance.oneShot.pitch = pitch;
        Instance.oneShot.PlayOneShot(c, volume * Instance.masterSfx);
    }

    // Picks one of name_0 .. name_(count-1) with a little pitch variation, so repeated
    // sounds (footsteps, page flips, creaks) never machine-gun the same sample.
    public static void PlayRandom(string prefix, int count, float volume = 1f, float pitchJitter = 0.06f)
    {
        Play(prefix + "_" + Random.Range(0, count), volume, 1f + Random.Range(-pitchJitter, pitchJitter));
    }

    public static AudioSource PlayAt(string name, Vector3 position, float volume = 1f, float minDistance = 1.5f, float maxDistance = 18f, float pitch = 1f)
    {
        var c = Clip(name);
        if (c == null) return null;
        var go = new GameObject("SFX_" + name);
        go.transform.position = position;
        var src = go.AddComponent<AudioSource>();
        src.clip = c;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.volume = volume * Instance.masterSfx;
        src.pitch = pitch;
        src.Play();
        Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.2f);
        return src;
    }

    // Starts (or retargets) a looping ambience bed. clip == null fades the bed out.
    public static void SetAmbience(string channel, string clip, float volume, float fadeSeconds = 2f)
    {
        if (Instance == null) return;
        Instance.SetBed(channel, clip, volume, fadeSeconds);
    }

    public static void SetAmbienceVolume(string channel, float volume, float fadeSeconds = 0.5f)
    {
        if (Instance == null || !Instance.beds.TryGetValue(channel, out var src) || src.clip == null) return;
        Instance.SetBed(channel, src.clip.name, volume, fadeSeconds);
    }

    public static void StopAllAmbience(float fadeSeconds = 1f)
    {
        if (Instance == null) return;
        foreach (var ch in new List<string>(Instance.beds.Keys)) Instance.SetBed(ch, null, 0f, fadeSeconds);
    }

    void SetBed(string channel, string clipName, float volume, float fade)
    {
        if (!beds.TryGetValue(channel, out var src))
        {
            src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            beds[channel] = src;
        }
        var clip = Clip(clipName);
        if (clip != null && src.clip != clip)
        {
            src.clip = clip;
            src.time = Random.Range(0f, clip.length * 0.5f);   // no two beds start in step
            src.Play();
        }
        if (bedFades.TryGetValue(channel, out var running) && running != null) StopCoroutine(running);
        bedFades[channel] = StartCoroutine(FadeBed(src, clip == null ? 0f : volume, fade, clip == null));
    }

    IEnumerator FadeBed(AudioSource src, float target, float duration, bool stopAtEnd)
    {
        float from = src.volume, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(from, target, t / Mathf.Max(0.01f, duration));
            yield return null;
        }
        src.volume = target;
        if (stopAtEnd) { src.Stop(); src.clip = null; }
    }
}
