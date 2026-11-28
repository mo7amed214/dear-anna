using UnityEngine;
using UnityEngine.InputSystem;

// Stanislav's notebook: two tabs on one sheet.
//   I -- "Kept"    : the things he has kept (letters, keepsakes), each with its lore text
//   J -- "Journal" : what he has learned -- people, memories, events, dreams -- recorded
//                    automatically as the story reveals them (StoryStateManager.AddJournal)
// Both read straight from StoryStateManager, so they are always current.
public class InventoryJournalUI : MonoBehaviour
{
    private enum Tab { Kept, Journal }
    private bool open;
    private Tab tab;
    private int selected;
    private Vector2 listScroll, bodyScroll;

    public static bool IsOpen { get; private set; }

    void Update()
    {
        if (ChapterDirector.Current == null || PauseMenu.IsPaused || CutscenePlayer.IsPlaying) return;
        var k = Keyboard.current;
        if (k == null) return;

        if (!open && !GameState.IsUIOpen && !DialogueManagerBlocking())
        {
            if (k.iKey.wasPressedThisFrame) Open(Tab.Kept);
            else if (k.jKey.wasPressedThisFrame) Open(Tab.Journal);
        }
        else if (open)
        {
            if (k.escapeKey.wasPressedThisFrame || (tab == Tab.Kept && k.iKey.wasPressedThisFrame) || (tab == Tab.Journal && k.jKey.wasPressedThisFrame)) Close();
            else if (k.iKey.wasPressedThisFrame) SwitchTo(Tab.Kept);
            else if (k.jKey.wasPressedThisFrame) SwitchTo(Tab.Journal);
        }
    }

    static bool DialogueManagerBlocking() => DialogueManager.Instance != null && DialogueManager.Instance.IsBlocking;

    void Open(Tab t)
    {
        open = IsOpen = true;
        GameState.IsUIOpen = true;
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("book_open", 0.7f);
        SwitchTo(t, false);
    }

    void SwitchTo(Tab t, bool sound = true)
    {
        tab = t; selected = 0; listScroll = bodyScroll = Vector2.zero;
        if (sound) AudioManager.PlayRandom("book_flip", 3, 0.6f);
    }

    void Close()
    {
        open = IsOpen = false;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
        AudioManager.Play("book_close", 0.7f);
    }

    void OnGUI()
    {
        if (!open) return;
        GUI.depth = -5;
        PaperUtil.EnsureNoScrollbarHover();
        float u = UIStyle.U;
        var story = StoryStateManager.Instance;

        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.55f));
        float w = Mathf.Min(1180 * u, Screen.width * 0.9f), h = Mathf.Min(720 * u, Screen.height * 0.86f);
        Rect sheet = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        UIStyle.PaperPanel(sheet);

        // Tabs, written across the top like headings on a page.
        DrawTab(new Rect(sheet.x + 40 * u, sheet.y + 26 * u, 200 * u, 36 * u), "Kept things", Tab.Kept, u);
        DrawTab(new Rect(sheet.x + 250 * u, sheet.y + 26 * u, 200 * u, 36 * u), "Journal", Tab.Journal, u);
        UIStyle.Rule(new Rect(sheet.x + 40 * u, sheet.y + 68 * u, sheet.width - 80 * u, 1));

        Rect list = new Rect(sheet.x + 40 * u, sheet.y + 86 * u, sheet.width * 0.34f, sheet.height - 150 * u);
        Rect body = new Rect(list.xMax + 40 * u, list.y, sheet.xMax - list.xMax - 80 * u, list.height);
        UIStyle.Rule(new Rect(list.xMax + 20 * u, list.y, 1, list.height));

        if (tab == Tab.Kept) DrawKept(story, list, body, u);
        else DrawJournal(story, list, body, u);

        var hint = UIStyle.Text(Mathf.RoundToInt(14 * u), UIStyle.InkFaded, TextAnchor.MiddleRight);
        GUI.Label(new Rect(sheet.x, sheet.yMax - 46 * u, sheet.width - 40 * u, 24 * u), "Esc to close", hint);
    }

    void DrawTab(Rect r, string label, Tab t, float u)
    {
        bool on = tab == t;
        var st = UIStyle.Text(Mathf.RoundToInt((on ? 26 : 22) * u), on ? UIStyle.Ink : UIStyle.InkFaded, TextAnchor.MiddleLeft, true);
        GUI.Label(r, label, st);
        if (on) UIStyle.Fill(new Rect(r.x, r.yMax - 2, st.CalcSize(new GUIContent(label)).x, 2), UIStyle.Ink);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !on) SwitchTo(t);
    }

    void DrawKept(StoryStateManager story, Rect list, Rect body, float u)
    {
        var items = story != null ? story.Items : null;
        if (items == null || items.Count == 0)
        {
            GUI.Label(list, "Nothing kept yet.", UIStyle.Text(Mathf.RoundToInt(17 * u), UIStyle.InkFaded));
            return;
        }
        selected = Mathf.Clamp(selected, 0, items.Count - 1);
        float row = 46 * u;
        listScroll = GUI.BeginScrollView(list, listScroll, new Rect(0, 0, list.width - 20, items.Count * row));
        for (int i = 0; i < items.Count; i++)
        {
            var d = ItemData.Load(items[i]);
            if (RowButton(new Rect(0, i * row, list.width - 24, row - 6 * u), d != null ? d.displayName : items[i], i == selected, u)) { selected = i; bodyScroll = Vector2.zero; AudioManager.Play("paper_rustle", 0.4f); }
        }
        GUI.EndScrollView();

        var data = ItemData.Load(items[selected]);
        if (data == null) return;
        float y = body.y;
        if (data.icon != null)
        {
            float ih = 170 * u, iw = ih * data.icon.width / Mathf.Max(1f, data.icon.height);
            GUI.DrawTexture(new Rect(body.x, y, iw, ih), data.icon, ScaleMode.ScaleToFit);
            y += ih + 16 * u;
        }
        GUI.Label(new Rect(body.x, y, body.width, 36 * u), data.displayName, UIStyle.Text(Mathf.RoundToInt(27 * u), UIStyle.Ink, TextAnchor.UpperLeft, true));
        y += 46 * u;
        ScrollText(new Rect(body.x, y, body.width, body.yMax - y), data.description, u);
    }

    void DrawJournal(StoryStateManager story, Rect list, Rect body, float u)
    {
        var entries = story != null ? story.Journal : null;
        if (entries == null || entries.Count == 0)
        {
            GUI.Label(list, "Nothing written down yet.", UIStyle.Text(Mathf.RoundToInt(17 * u), UIStyle.InkFaded));
            return;
        }
        selected = Mathf.Clamp(selected, 0, entries.Count - 1);
        float row = 46 * u;
        // Grouped by category, in the order things were learned.
        string[] order = { "People", "Memories", "Events", "Dreams", "Thoughts" };
        int rows = entries.Count + order.Length;
        listScroll = GUI.BeginScrollView(list, listScroll, new Rect(0, 0, list.width - 20, rows * row));
        float y = 0;
        foreach (var cat in order)
        {
            bool any = false;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].category != cat) continue;
                if (!any)
                {
                    GUI.Label(new Rect(0, y + 8 * u, list.width, 24 * u), cat.ToUpperInvariant(), UIStyle.Text(Mathf.RoundToInt(12 * u), UIStyle.InkFaded));
                    y += 34 * u; any = true;
                }
                if (RowButton(new Rect(0, y, list.width - 24, row - 6 * u), entries[i].title, i == selected, u)) { selected = i; bodyScroll = Vector2.zero; AudioManager.Play("paper_rustle", 0.4f); }
                y += row;
            }
        }
        GUI.EndScrollView();

        var e = entries[selected];
        GUI.Label(new Rect(body.x, body.y, body.width, 36 * u), e.title, UIStyle.Text(Mathf.RoundToInt(27 * u), UIStyle.Ink, TextAnchor.UpperLeft, true));
        ScrollText(new Rect(body.x, body.y + 50 * u, body.width, body.height - 50 * u), e.body, u);
    }

    bool RowButton(Rect r, string label, bool selectedRow, float u)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        if (selectedRow) UIStyle.Fill(r, new Color(UIStyle.Ink.r, UIStyle.Ink.g, UIStyle.Ink.b, 0.10f));
        else if (hover) UIStyle.Fill(r, new Color(UIStyle.Ink.r, UIStyle.Ink.g, UIStyle.Ink.b, 0.05f));
        GUI.Label(new Rect(r.x + 12 * u, r.y, r.width - 12 * u, r.height), label, UIStyle.Text(Mathf.RoundToInt(18 * u), selectedRow ? UIStyle.Ink : UIStyle.InkFaded, TextAnchor.MiddleLeft));
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void ScrollText(Rect r, string text, float u)
    {
        var st = UIStyle.Text(Mathf.RoundToInt(19 * u), UIStyle.Ink);
        float th = st.CalcHeight(new GUIContent(text), r.width - 24);
        bodyScroll = GUI.BeginScrollView(r, bodyScroll, new Rect(0, 0, r.width - 20, Mathf.Max(r.height, th + 20)));
        GUI.Label(new Rect(0, 0, r.width - 24, th + 10), text, st);
        GUI.EndScrollView();
    }
}
