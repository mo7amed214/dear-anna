using UnityEngine;
using UnityEngine.InputSystem;

// Esc while nothing else is open: resume, restart the chapter from its beginning, return
// to the title screen, or quit. Time stops underneath it.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    private int lastUiFrame = -10;   // last frame a paper UI was open (its own Esc must not pause)

    void LateUpdate()
    {
        if (GameState.IsUIOpen || InventoryJournalUI.IsOpen) lastUiFrame = Time.frameCount;
    }

    void Update()
    {
        if (ChapterDirector.Current == null || SceneLoader.IsLoading || CutscenePlayer.IsPlaying) return;
        var k = Keyboard.current;
        if (k == null || !k.escapeKey.wasPressedThisFrame) return;

        if (IsPaused) { Resume(); return; }
        if (GameState.IsUIOpen || InventoryJournalUI.IsOpen || lastUiFrame >= Time.frameCount - 1) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsBlocking) return;
        Pause();
    }

    void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
    }

    void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
    }

    void OnGUI()
    {
        if (!IsPaused) return;
        GUI.depth = -900;
        float u = UIStyle.U;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.72f));

        float w = 420 * u, h = 470 * u;
        Rect r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        UIStyle.PaperPanel(r, true);
        GUI.Label(new Rect(r.x, r.y + 34 * u, w, 50 * u), "Dear Anna", UIStyle.Text(Mathf.RoundToInt(38 * u), UIStyle.Ink, TextAnchor.MiddleCenter, true));
        int ch = StoryStateManager.Instance != null ? StoryStateManager.Instance.CurrentChapter : 1;
        GUI.Label(new Rect(r.x, r.y + 84 * u, w, 26 * u), "Chapter " + SceneLoader.Roman(ch) + "  -  " + SceneLoader.ChapterTitles[Mathf.Clamp(ch, 0, 3)],
            UIStyle.Text(Mathf.RoundToInt(16 * u), UIStyle.InkFaded, TextAnchor.MiddleCenter));
        UIStyle.Rule(new Rect(r.x + 60 * u, r.y + 124 * u, w - 120 * u, 1));

        float bw = w - 120 * u, bx = r.x + 60 * u, by = r.y + 150 * u, step = 64 * u;
        if (MenuButton(new Rect(bx, by, bw, 48 * u), "Resume", u)) Resume();
        if (MenuButton(new Rect(bx, by + step, bw, 48 * u), "Restart chapter", u))
        {
            Resume();
            StoryStateManager.Instance.RestoreChapterStart(ch);
            SceneLoader.LoadChapterDirect(ch);
        }
        if (MenuButton(new Rect(bx, by + step * 2, bw, 48 * u), "Title screen", u)) { Resume(); SceneLoader.LoadMainMenu(); }
        if (MenuButton(new Rect(bx, by + step * 3, bw, 48 * u), "Quit", u)) Application.Quit();
    }

    // Shared with the main menu: a word on the page that darkens and gains a rule on hover.
    public static bool MenuButton(Rect r, string label, float u, bool enabled = true, bool onDark = false)
    {
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        Color baseCol = onDark ? UIStyle.Bone : UIStyle.Ink;
        Color c = !enabled ? new Color(baseCol.r, baseCol.g, baseCol.b, 0.3f) : hover ? (onDark ? Color.white : Color.black) : new Color(baseCol.r, baseCol.g, baseCol.b, onDark ? 0.75f : 0.85f);
        var st = UIStyle.Text(Mathf.RoundToInt((hover ? 25 : 24) * u), c, TextAnchor.MiddleCenter);
        if (onDark) UIStyle.ShadowLabel(r, label, st); else GUI.Label(r, label, st);
        if (hover)
        {
            float tw = st.CalcSize(new GUIContent(label)).x;
            UIStyle.Fill(new Rect(r.center.x - tw / 2f, r.yMax - 8 * u, tw, 1), c);
        }
        bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clicked) AudioManager.Play("ui_select", 0.5f);
        return clicked;
    }
}
