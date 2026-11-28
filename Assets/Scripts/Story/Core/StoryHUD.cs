using System.Collections.Generic;
using UnityEngine;

// The in-game HUD, kept as quiet as the story it serves:
//   * top left  -- the current objective, written on a slip of paper; it brightens and
//                  slides in when the story moves on, then settles back to half-strength
//   * under it  -- Stanislav's composure (his nerves), the game's status indicator
//   * top right -- short notices ("Kept: Anna's letter", "Journal: Yakov Petrovich")
//   * bottom    -- the three keys that open his things
// Low composure also darkens the edges of the screen and raises a heartbeat underneath
// everything, so the meter is felt before it is read.
public class StoryHUD : MonoBehaviour
{
    private class Toast { public string text; public float born; }
    private readonly List<Toast> toasts = new List<Toast>();
    private bool subscribed;
    private float shownComposure = 60f;
    private float heartVolume;

    void Update()
    {
        var story = StoryStateManager.Instance;
        if (!subscribed && story != null)
        {
            story.OnNotification += msg => toasts.Add(new Toast { text = msg, born = Time.unscaledTime });
            subscribed = true;
        }
        if (story != null) shownComposure = Mathf.MoveTowards(shownComposure, story.Composure, Time.deltaTime * 12f);
        toasts.RemoveAll(t => Time.unscaledTime - t.born > 5.5f);

        // Heartbeat bed: silent while steady, rising as composure falls below 40.
        if (ChapterDirector.Current != null && story != null)
        {
            float target = Mathf.Clamp01((40f - shownComposure) / 40f) * 0.55f;
            if (Mathf.Abs(target - heartVolume) > 0.02f)
            {
                heartVolume = target;
                if (heartVolume > 0.01f) AudioManager.SetAmbience("heart", shownComposure < 20f ? "heartbeat_fast" : "heartbeat_slow", heartVolume, 1.5f);
                else AudioManager.SetAmbience("heart", null, 0f, 1.5f);
            }
        }
    }

    bool Visible => ChapterDirector.Current != null && !ChapterDirector.Current.HideHUD && !GameState.IsUIOpen
                    && !CutscenePlayer.IsPlaying && !SceneLoader.IsLoading && !PauseMenu.IsPaused && ScreenFader.Alpha < 0.5f;

    void OnGUI()
    {
        if (ChapterDirector.Current == null) return;
        GUI.depth = 10;
        float u = UIStyle.U;

        // Composure vignette is drawn even under open paper UI: it is his state, not a widget.
        if (!CutscenePlayer.IsPlaying)
        {
            float v = Mathf.Clamp01((45f - shownComposure) / 45f);
            if (v > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.08f, 0f, 0f, v * 0.75f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), UIStyle.Vignette);
                GUI.color = prev;
            }
        }

        if (!Visible) return;
        DrawObjective(u);
        DrawToasts(u);
        DrawKeys(u);
    }

    void DrawObjective(float u)
    {
        var om = ObjectiveManager.Instance;
        if (om == null || string.IsNullOrEmpty(om.Current)) return;

        float since = Time.unscaledTime - om.ChangedAt;
        float fresh = 1f - Mathf.Clamp01((since - 4f) / 1.5f);       // full strength for 4 s after a change
        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / 0.6f));
        float alpha = Mathf.Lerp(0.62f, 1f, fresh) * slide;

        float w = 380 * u;
        var body = UIStyle.Text(Mathf.RoundToInt(19 * u), UIStyle.Ink);
        float h = body.CalcHeight(new GUIContent(om.Current), w - 36 * u) + 74 * u;
        Rect r = new Rect(28 * u - (1f - slide) * 40 * u, 26 * u, w, h);

        UIStyle.PaperPanel(r, false, alpha);
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.Label(new Rect(r.x + 18 * u, r.y + 12 * u, w - 36 * u, 22 * u), "OBJECTIVE", UIStyle.Text(Mathf.RoundToInt(12 * u), UIStyle.InkFaded));
        GUI.Label(new Rect(r.x + 18 * u, r.y + 32 * u, w - 36 * u, h), om.Current, body);

        // Composure: a pencil-thin bar on the same slip, with its name beside it.
        var story = StoryStateManager.Instance;
        if (story != null)
        {
            float by = r.yMax - 22 * u;
            GUI.Label(new Rect(r.x + 18 * u, by - 7 * u, 110 * u, 18 * u), "COMPOSURE", UIStyle.Text(Mathf.RoundToInt(11 * u), UIStyle.InkFaded));
            Rect bar = new Rect(r.x + 120 * u, by, w - 140 * u, 3 * u);
            UIStyle.Fill(bar, new Color(UIStyle.Ink.r, UIStyle.Ink.g, UIStyle.Ink.b, 0.18f * alpha));
            Color fill = Color.Lerp(UIStyle.Blood, UIStyle.Ink, Mathf.Clamp01(shownComposure / 60f));
            UIStyle.Fill(new Rect(bar.x, bar.y, bar.width * shownComposure / 100f, bar.height), new Color(fill.r, fill.g, fill.b, alpha));
        }
        GUI.color = Color.white;
    }

    void DrawToasts(float u)
    {
        float y = 26 * u;
        foreach (var t in toasts)
        {
            float age = Time.unscaledTime - t.born;
            float a = Mathf.Clamp01(age / 0.35f) * Mathf.Clamp01((5.5f - age) / 0.8f);
            var st = UIStyle.Text(Mathf.RoundToInt(16 * u), UIStyle.Ink, TextAnchor.MiddleLeft);
            float w = Mathf.Min(460 * u, st.CalcSize(new GUIContent(t.text)).x + 40 * u);
            Rect r = new Rect(Screen.width - w - 28 * u, y, w, 40 * u);
            UIStyle.PaperPanel(r, false, a);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(r.x + 20 * u, r.y, r.width - 30 * u, r.height), t.text, st);
            GUI.color = Color.white;
            y += 50 * u;
        }
    }

    void DrawKeys(float u)
    {
        // Give the bottom of the screen to a prompt whenever there is one.
        if (Time.frameCount - PaperUtil.LastPromptFrame <= 2) return;
        var st = UIStyle.Text(Mathf.RoundToInt(14 * u), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, 0.55f), TextAnchor.LowerRight);
        UIStyle.ShadowLabel(new Rect(Screen.width - 640 * u, Screen.height - 40 * u, 612 * u, 24 * u),
            "I  kept things      J  journal      L  letters      Esc  pause", st);
    }
}
