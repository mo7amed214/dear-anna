using System.Collections.Generic;
using UnityEngine;

// Small helpers every narrative script shares, so each one doesn't re-implement them.

// "Is the player looking at this?" -- the same centre-of-screen test the original
// interaction scripts use (PaintingNarration, TypewriterInteract...), in one place.
public static class Gaze
{
    public static bool IsLookingAt(Component target, float distance, float radius = 0f)
    {
        Camera cam = Camera.main;
        if (cam == null || target == null) return false;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (radius <= 0f)
        {
            // Story trigger zones are invisible volumes: the eye passes straight through them.
            if (Physics.Raycast(ray, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.transform == target.transform || hit.collider.transform.IsChildOf(target.transform);
            return false;
        }

        // Sphere-cast for small props: accept the target if it is the nearest solid thing hit.
        var hits = Physics.SphereCastAll(ray, radius, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue; bool isTarget = false;
        foreach (var h in hits)
        {
            bool mine = h.collider.transform == target.transform || h.collider.transform.IsChildOf(target.transform);
            if (!mine && (h.collider.isTrigger || h.distance < 0.05f)) continue;
            if (h.distance < best) { best = h.distance; isTarget = mine; }
        }
        return isTarget;
    }
}

// Freezing the player is requested by several systems at once (a letter is open while a
// thought plays, a cutscene runs during a fade...). Each one locks with itself as the key
// and unlocks the same way; the player only moves again when nobody holds a lock.
public static class PlayerControl
{
    private static readonly HashSet<object> moveLocks = new HashSet<object>();
    private static readonly HashSet<object> lookLocks = new HashSet<object>();
    private static FirstPersonMove fpm;

    public static FirstPersonMove Player
    {
        get
        {
            if (fpm == null) fpm = Object.FindAnyObjectByType<FirstPersonMove>();
            return fpm;
        }
    }

    public static void Lock(object owner, bool movement = true, bool look = true)
    {
        if (movement) moveLocks.Add(owner);
        if (look) lookLocks.Add(owner);
        Apply();
    }

    public static void Unlock(object owner)
    {
        moveLocks.Remove(owner);
        lookLocks.Remove(owner);
        Apply();
    }

    // Scene changes leave stale owners behind -- every chapter starts with a clean slate.
    public static void ClearAll()
    {
        moveLocks.Clear(); lookLocks.Clear(); fpm = null;
    }

    static void Apply()
    {
        var p = Player;
        if (p == null) return;
        p.canMove = moveLocks.Count == 0;
        p.canLook = lookLocks.Count == 0;
    }

    public static void ShowCursor(bool show)
    {
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = show;
    }
}

// The one place the game's look is defined. Every new screen (subtitles, objective note,
// inventory, journal, book, loading card, menus) is drawn from these colours, fonts and
// panels, so the whole game reads as one hand-made object: ink on aged paper, a single
// warm accent, and nothing else.
public static class UIStyle
{
    public static readonly Color Ink = new Color(0.22f, 0.16f, 0.10f);
    public static readonly Color InkFaded = new Color(0.35f, 0.28f, 0.20f);
    public static readonly Color Paper = new Color(0.93f, 0.87f, 0.74f);
    public static readonly Color Bone = new Color(0.90f, 0.86f, 0.78f);       // text on dark
    public static readonly Color Accent = new Color(0.95f, 0.72f, 0.25f);     // same gold as the prompts
    public static readonly Color Blood = new Color(0.55f, 0.04f, 0.06f);
    public static readonly Color Night = new Color(0.035f, 0.03f, 0.028f);

    private static Texture2D paperTex, paperTallTex, white, vignette;

    public static Texture2D PaperTexture => paperTex != null ? paperTex : (paperTex = PaperUtil.MakePaperTexture(512, 384));
    public static Texture2D PaperTall => paperTallTex != null ? paperTallTex : (paperTallTex = PaperUtil.MakePaperTexture(384, 512));
    public static Texture2D White => white != null ? white : (white = Texture2D.whiteTexture);

    // Soft dark edges, used for the composure vignette and behind title cards.
    public static Texture2D Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int s = 256;
            vignette = new Texture2D(s, s, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s / 2f) / (s / 2f), dy = (y - s / 2f) / (s / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0.45f, 1.25f, d);
                    vignette.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            vignette.Apply();
            return vignette;
        }
    }

    public static void Fill(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, White);
        GUI.color = prev;
    }

    // A sheet of paper with a thin ink edge -- the base of every panel.
    public static void PaperPanel(Rect r, bool tall = false, float alpha = 1f)
    {
        Color prev = GUI.color;
        Fill(new Rect(r.x + 6, r.y + 8, r.width, r.height), new Color(0f, 0f, 0f, 0.35f * alpha));
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(r, tall ? PaperTall : PaperTexture, ScaleMode.StretchToFill);
        GUI.color = prev;
        Rule(new Rect(r.x, r.y, r.width, 1), alpha);
        Rule(new Rect(r.x, r.yMax - 1, r.width, 1), alpha);
        Rule(new Rect(r.x, r.y, 1, r.height), alpha);
        Rule(new Rect(r.xMax - 1, r.y, 1, r.height), alpha);
    }

    public static void Rule(Rect r, float alpha = 1f) => Fill(r, new Color(Ink.r, Ink.g, Ink.b, 0.55f * alpha));

    public static GUIStyle Text(int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool letterFont = false, FontStyle fs = FontStyle.Normal)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            font = letterFont ? PaperUtil.LetterFont : fs == FontStyle.Italic ? PaperUtil.ItalicFont : fs == FontStyle.Bold ? PaperUtil.BoldFont : PaperUtil.GameFont,
            fontSize = size,
            alignment = anchor,
            wordWrap = true,
            richText = true,
            fontStyle = FontStyle.Normal
        };
        foreach (var st in new[] { s.normal, s.hover, s.active, s.focused, s.onNormal, s.onHover, s.onActive, s.onFocused })
            st.textColor = color;
        return s;
    }

    // Text on a dark background with a soft shadow so it stays legible over any frame.
    public static void ShadowLabel(Rect r, string text, GUIStyle style, float alpha = 1f)
    {
        var shadow = new GUIStyle(style);
        foreach (var st in new[] { shadow.normal, shadow.hover, shadow.active, shadow.focused })
            st.textColor = new Color(0f, 0f, 0f, 0.85f * alpha);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), StripColour(text), shadow);
        Color c = style.normal.textColor;
        var front = new GUIStyle(style);
        front.normal.textColor = new Color(c.r, c.g, c.b, c.a * alpha);
        GUI.Label(r, text, front);
    }

    static string StripColour(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<color=[^>]*>|</color>", "");

    // Screen-relative sizing so every screen keeps its proportions at any resolution.
    public static float U => Mathf.Max(0.9f, Screen.height / 1080f);
}
