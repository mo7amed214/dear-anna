using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Plays DialogueData sequences.
//
// "Dear Anna" has no dialogue box -- other people only reach Stanislav through letters, and
// the only voice in the room is his own. So a sequence is shown as a quiet subtitle: the
// line types itself out near the bottom of the screen, holds, fades, and the next one
// follows. The structure the course asks for is all here -- data in ScriptableObjects
// (DialogueData), logic in this manager, display in OnGUI below, kept apart -- just
// presented the way a thought, not a conversation, would be.
//
// Non-blocking sequences play while the player keeps moving; blocking ones (waking from a
// dream) hold the player still, and can be hurried with E / Space / click.
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    public float charsPerSecond = 38f;

    public event Action<DialogueData> OnDialogueFinished;

    private class Request { public DialogueData data; public Action done; }
    private readonly Queue<Request> queue = new Queue<Request>();
    private Request current;
    private int lineIndex;
    private float revealed;       // characters revealed so far (fractional)
    private float holdTimer;
    private float lineAlpha;
    private bool fadingOut;
    private int startedFrame;
    private AudioSource voice;
    private bool ownsUI;

    public bool IsPlaying => current != null;
    public bool IsBlocking => current != null && current.data.blocking;

    void Awake()
    {
        Instance = this;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
    }

    // Queue a sequence. onFinished runs after its last line has faded.
    public static void Play(DialogueData data, Action onFinished = null)
    {
        if (Instance == null || data == null || data.lines == null || data.lines.Length == 0) { onFinished?.Invoke(); return; }
        Instance.queue.Enqueue(new Request { data = data, done = onFinished });
        if (Instance.current == null) Instance.Next();
    }

    // Coroutine-friendly: yield return DialogueManager.PlayAndWait(data);
    public static IEnumerator PlayAndWait(DialogueData data)
    {
        bool finished = false;
        Play(data, () => finished = true);
        while (!finished) yield return null;
    }

    // Drops everything queued (a scene change, the chase starting mid-thought).
    public static void Clear()
    {
        if (Instance == null) return;
        Instance.queue.Clear();
        if (Instance.current != null) PlayerControl.Unlock(Instance);
        if (Instance.ownsUI) { GameState.IsUIOpen = false; Instance.ownsUI = false; }
        Instance.current = null;
        Instance.voice.Stop();
    }

    void Next()
    {
        if (queue.Count == 0) { current = null; return; }
        current = queue.Dequeue();
        lineIndex = -1;
        startedFrame = Time.frameCount;
        if (current.data.blocking)
        {
            // A blocking thought owns the screen: no prompts, no crosshair, no interactions.
            PlayerControl.Lock(this);
            ownsUI = !GameState.IsUIOpen;
            if (ownsUI) GameState.IsUIOpen = true;
        }
        AdvanceLine();
    }

    void AdvanceLine()
    {
        lineIndex++;
        if (lineIndex >= current.data.lines.Length) { Finish(); return; }

        var line = current.data.lines[lineIndex];
        revealed = 0f;
        fadingOut = false;
        lineAlpha = 0f;
        string text = line.text ?? "";
        holdTimer = line.holdSeconds > 0f ? line.holdSeconds : Mathf.Clamp(1.6f + text.Length * 0.045f, 2.2f, 7.5f);
        if (line.voice != null)
        {
            voice.clip = line.voice;
            voice.Play();
            holdTimer = Mathf.Max(holdTimer, line.voice.length - text.Length / charsPerSecond + 0.4f);
        }
        if (!string.IsNullOrEmpty(line.sfx)) AudioManager.Play(line.sfx);
    }

    void Finish()
    {
        var done = current;
        if (done.data.blocking)
        {
            PlayerControl.Unlock(this);
            if (ownsUI) { GameState.IsUIOpen = false; ownsUI = false; }
        }
        if (!string.IsNullOrEmpty(done.data.flagToSetWhenFinished)) StoryStateManager.Set(done.data.flagToSetWhenFinished);
        if (!string.IsNullOrEmpty(done.data.journalTitle) && StoryStateManager.Instance != null)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in done.data.lines) sb.Append(l.text).Append("\n\n");
            StoryStateManager.Instance.AddJournal(string.IsNullOrEmpty(done.data.journalCategory) ? "Thoughts" : done.data.journalCategory,
                done.data.journalTitle, sb.ToString().Trim());
        }
        current = null;
        OnDialogueFinished?.Invoke(done.data);
        done.done?.Invoke();
        if (current == null) Next();
    }

    void Update()
    {
        if (current == null) return;
        var line = current.data.lines[lineIndex];
        string text = line.text ?? "";

        if (fadingOut)
        {
            lineAlpha -= Time.deltaTime * 2.5f;
            if (lineAlpha <= 0f) AdvanceLine();
            return;
        }

        lineAlpha = Mathf.Min(1f, lineAlpha + Time.deltaTime * 4f);
        if (revealed < text.Length)
        {
            revealed = Mathf.Min(text.Length, revealed + charsPerSecond * Time.deltaTime);
        }
        else
        {
            holdTimer -= Time.deltaTime;
            if (holdTimer <= 0f) fadingOut = true;
        }

        // Hurrying a blocking thought: first press finishes the line, second moves on.
        if (current.data.blocking && Time.frameCount > startedFrame && AdvancePressed())
        {
            if (revealed < text.Length) revealed = text.Length;
            else fadingOut = true;
        }
    }

    static bool AdvancePressed()
    {
        var k = Keyboard.current; var m = Mouse.current;
        return (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame);
    }

    void OnGUI()
    {
        if (current == null || lineIndex < 0 || lineIndex >= current.data.lines.Length) return;
        if (CutscenePlayer.IsPlaying) return;
        GUI.depth = -20;

        var line = current.data.lines[lineIndex];
        string text = line.text ?? "";
        int n = Mathf.Clamp(Mathf.FloorToInt(revealed), 0, text.Length);
        // The unrevealed tail is laid out but transparent, so wrapping never jumps.
        string shown = text.Substring(0, n) + "<color=#00000000>" + text.Substring(n) + "</color>";

        float u = UIStyle.U;
        float w = Mathf.Min(Screen.width * 0.62f, 1100f * u);
        var style = UIStyle.Text(Mathf.RoundToInt(25 * u), UIStyle.Bone, TextAnchor.LowerCenter, false, FontStyle.Italic);
        float h = style.CalcHeight(new GUIContent(text), w) + 10;
        Rect r = new Rect((Screen.width - w) / 2f, Screen.height - 120 * u - h, w, h);

        // A faint band of shade behind the words -- not a box, just enough to read over a lamp.
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.38f * lineAlpha);
        GUI.DrawTexture(new Rect(r.x - 80 * u, r.y - 18 * u, r.width + 160 * u, r.height + 36 * u), SoftBand);
        GUI.color = prev;
        UIStyle.ShadowLabel(r, shown, style, lineAlpha);
    }

    // A horizontal band that fades out at its ends and edges.
    private static Texture2D softBand;
    static Texture2D SoftBand
    {
        get
        {
            if (softBand != null) return softBand;
            const int w = 256, h = 64;
            softBand = new Texture2D(w, h, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ex = Mathf.Sin(Mathf.PI * x / (w - 1));
                    float ey = Mathf.Sin(Mathf.PI * y / (h - 1));
                    softBand.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(ex, 0.8f) * Mathf.Pow(ey, 1.4f)));
                }
            softBand.Apply();
            return softBand;
        }
    }
}
