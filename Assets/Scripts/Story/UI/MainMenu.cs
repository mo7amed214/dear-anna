using UnityEngine;
using UnityEngine.InputSystem;

// The title screen. A red poppy growing out of a grey Petersburg street at night -- the
// same single kept colour as the flowers in his room -- drifting slowly in the dark, with
// Chopin under it.
//
//   Begin     -- a new story from Chapter One
//   Continue  -- the latest chapter reached, with the choices made in it
//   Chapters  -- any chapter already reached, in story order
//   Quit
public class MainMenu : MonoBehaviour
{
    public AudioClip music;

    private Texture2D portrait;
    private bool chapters;
    private float t, fadeIn;
    private AudioSource src;

    void Start()
    {
        portrait = Resources.Load<Texture2D>("UI/MenuPortrait");
        GameState.IsUIOpen = false;
        GameState.IsDreaming = false;
        Time.timeScale = 1f;
        PlayerControl.ShowCursor(true);
        ScreenFader.Fade(1f, 0f, 2.5f);
        if (music != null)
        {
            src = gameObject.AddComponent<AudioSource>();
            src.clip = music; src.loop = true; src.volume = 0f; src.spatialBlend = 0f;
            src.Play();
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        fadeIn = Mathf.Clamp01(t / 2.5f);
        if (src != null) src.volume = Mathf.Lerp(0f, 0.5f, Mathf.Clamp01(t / 4f));
        if (chapters && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { chapters = false; AudioManager.Play("ui_back", 0.5f); }
    }

    void OnGUI()
    {
        float u = UIStyle.U;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), UIStyle.Night);

        // The poppy in the grey street, on the right, the full height of the screen, breathing
        // very slowly in and out of the dark. Drawn untinted so its red stays the one pure
        // colour, like the flowers and the blood in the game; the vignette melts its edges
        // into the black of the menu.
        if (portrait != null)
        {
            float h = Screen.height * 1.02f;
            float w = h * portrait.width / portrait.height;
            float zoom = 1f + 0.03f * Mathf.Sin(t * 0.12f);
            Rect r = new Rect(Screen.width * 0.68f - w * zoom / 2f, (Screen.height - h * zoom) / 2f, w * zoom, h * zoom);
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.95f * fadeIn);
            GUI.DrawTexture(r, portrait, ScaleMode.ScaleToFit);
            GUI.color = new Color(UIStyle.Night.r, UIStyle.Night.g, UIStyle.Night.b, 1f);
            GUI.DrawTexture(new Rect(r.x - r.width * 0.25f, r.y - r.height * 0.25f, r.width * 1.5f, r.height * 1.5f), UIStyle.Vignette);
            // No hard edge anywhere: every side of the picture dissolves into the night.
            GUI.DrawTexture(new Rect(r.x - 2, r.y, r.width * 0.38f, r.height), EdgeFade(0));
            GUI.DrawTexture(new Rect(r.xMax - r.width * 0.22f, r.y, r.width * 0.22f + 2, r.height), EdgeFade(1));
            GUI.DrawTexture(new Rect(r.x, r.y - 2, r.width, r.height * 0.14f), EdgeFade(2));
            GUI.DrawTexture(new Rect(r.x, r.yMax - r.height * 0.12f, r.width, r.height * 0.12f + 2), EdgeFade(3));
            GUI.color = prev;
        }

        float x = Screen.width * 0.1f, w2 = Mathf.Min(560 * u, Screen.width * 0.38f);
        float y = Screen.height * 0.24f;
        Color bone = UIStyle.Bone;
        GUI.color = new Color(1, 1, 1, fadeIn);
        GUI.Label(new Rect(x, y, w2 + 200 * u, 130 * u), "Dear Anna", UIStyle.Text(Mathf.RoundToInt(104 * u), bone, TextAnchor.MiddleLeft, true));
        GUI.Label(new Rect(x + 6 * u, y + 128 * u, w2, 28 * u), "ST. PETERSBURG, 1909", UIStyle.Text(Mathf.RoundToInt(16 * u), new Color(bone.r, bone.g, bone.b, 0.55f), TextAnchor.MiddleLeft));
        UIStyle.Fill(new Rect(x + 6 * u, y + 172 * u, 90 * u, 1), new Color(bone.r, bone.g, bone.b, 0.3f * fadeIn));

        float by = y + 210 * u, step = 58 * u, bw = 360 * u;
        int unlocked = StoryStateManager.UnlockedChapter;
        if (!chapters)
        {
            if (LeftButton(new Rect(x, by, bw, 48 * u), "Begin", u))
            {
                StoryStateManager.Instance.NewGame();
                SceneLoader.LoadChapterDirect(1);
            }
            if (LeftButton(new Rect(x, by + step, bw, 48 * u), "Continue", u, unlocked > 1))
            {
                StoryStateManager.Instance.RestoreChapterStart(unlocked);
                SceneLoader.LoadChapterDirect(unlocked);
            }
            if (LeftButton(new Rect(x, by + step * 2, bw, 48 * u), "Chapters", u)) chapters = true;
            if (LeftButton(new Rect(x, by + step * 3, bw, 48 * u), "Quit", u)) Application.Quit();
        }
        else
        {
            for (int c = 1; c <= 3; c++)
            {
                bool open = c <= unlocked;
                string label = SceneLoader.Roman(c) + "   " + (open ? SceneLoader.ChapterTitles[c] : "- - -");
                if (LeftButton(new Rect(x, by + step * (c - 1), bw + 120 * u, 48 * u), label, u, open))
                {
                    StoryStateManager.Instance.RestoreChapterStart(c);
                    SceneLoader.LoadChapterDirect(c);
                }
            }
            if (LeftButton(new Rect(x, by + step * 3.4f, bw, 48 * u), "Back", u)) chapters = false;
        }

        var foot = UIStyle.Text(Mathf.RoundToInt(13 * u), new Color(bone.r, bone.g, bone.b, 0.35f), TextAnchor.LowerLeft);
        GUI.Label(new Rect(x, Screen.height - 60 * u, 900 * u, 24 * u), "Headphones recommended.   WASD walk   Mouse look   E / click interact", foot);
        GUI.color = Color.white;
    }

    // Soft ramps (opaque at one edge, clear at the other), tinted by GUI.color.
    // side: 0 = opaque on the left, 1 = right, 2 = top, 3 = bottom.
    private static readonly Texture2D[] fades = new Texture2D[4];
    static Texture2D EdgeFade(int side)
    {
        if (fades[side] != null) return fades[side];
        bool horizontal = side < 2;
        var tex = new Texture2D(horizontal ? 64 : 1, horizontal ? 1 : 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++)
        {
            float k = i / 63f;
            // GUI textures run bottom-up, so "top" is the high end of the ramp.
            float a = side == 0 ? 1f - k : side == 1 ? k : side == 2 ? k : 1f - k;
            a = a * a * (3f - 2f * a);
            if (horizontal) tex.SetPixel(i, 0, new Color(1, 1, 1, a)); else tex.SetPixel(0, i, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return fades[side] = tex;
    }

    // Left-aligned word buttons, matching the pause menu's on-hover rule.
    bool LeftButton(Rect r, string label, float u, bool enabled = true)
    {
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        Color bone = UIStyle.Bone;
        Color c = !enabled ? new Color(bone.r, bone.g, bone.b, 0.22f) : hover ? Color.white : new Color(bone.r, bone.g, bone.b, 0.72f);
        var st = UIStyle.Text(Mathf.RoundToInt(28 * u), c, TextAnchor.MiddleLeft);
        GUI.Label(new Rect(r.x + (hover ? 8 * u : 0), r.y, r.width, r.height), label, st);
        if (hover) UIStyle.Fill(new Rect(r.x - 22 * u, r.center.y, 12 * u, 1), Color.white);
        bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clicked) AudioManager.Play("ui_select", 0.5f);
        return clicked;
    }
}
