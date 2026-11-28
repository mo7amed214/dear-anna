using System.Collections;
using UnityEngine;

// A full-screen colour layer drawn above everything else: fades to and from black for
// sleep, chapter changes and the dream's blackout, and the white flash of waking.
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    private float alpha;
    private Color colour = Color.black;
    private Coroutine running;

    public static float Alpha => Instance != null ? Instance.alpha : 0f;

    void Awake() { Instance = this; }

    public static void Set(float a, Color? c = null)
    {
        if (Instance == null) return;
        if (Instance.running != null) Instance.StopCoroutine(Instance.running);
        Instance.colour = c ?? Color.black;
        Instance.alpha = a;
    }

    // Usage from a coroutine: yield return ScreenFader.Fade(0f, 1f, 1.2f);
    public static Coroutine Fade(float from, float to, float seconds, Color? c = null)
    {
        if (Instance == null) return null;
        if (Instance.running != null) Instance.StopCoroutine(Instance.running);
        Instance.colour = c ?? Color.black;
        Instance.running = Instance.StartCoroutine(Instance.FadeRoutine(from, to, seconds));
        return Instance.running;
    }

    public static Coroutine FadeTo(float to, float seconds, Color? c = null) => Fade(Alpha, to, seconds, c);

    IEnumerator FadeRoutine(float from, float to, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, seconds)));
            yield return null;
        }
        alpha = to;
        running = null;
    }

    void OnGUI()
    {
        if (alpha <= 0.001f) return;
        GUI.depth = -1000;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(colour.r, colour.g, colour.b, alpha));
    }
}
