using UnityEngine;
using UnityEngine.InputSystem;

// The writing book on the desk. Beside his letters, Stanislav writes his own story down,
// a little at a time -- each sitting becomes one small bound book (a BookNoteData), placed
// on the book stand where it can be read again.
//
// Writing works like the typewriter, but by hand: the open book shows the page so far on
// the left and, on the right, the sentences he could write next. Each choice scratches
// onto the page; when the note is finished it is bound and stood on the shelf.
public class BookWriter : MonoBehaviour
{
    public float interactDistance = 2.4f;
    public BookNoteData[] notes;          // in story order; the first available one is offered
    public BookStand stand;

    private bool lookingAt, writing, finished;
    private BookNoteData active;
    private string[] chosen;
    private int line;
    private float inkReveal;              // characters of the newest sentence revealed

    BookNoteData Available()
    {
        var story = StoryStateManager.Instance;
        if (story == null || notes == null) return null;
        // Newest first: the note the story has just reached is the one he wants to write,
        // even if an earlier, optional one was left unwritten.
        for (int i = notes.Length - 1; i >= 0; i--)
        {
            var n = notes[i];
            if (n == null) continue;
            if (story.HasFlag(n.flagOnWritten)) continue;
            if (story.HasAll(n.requiredFlags)) return n;
        }
        return null;
    }

    void Update()
    {
        if (GameState.IsDreaming) { lookingAt = false; return; }
        if (!writing)
        {
            lookingAt = Gaze.IsLookingAt(this, interactDistance, 0.12f);
            if (lookingAt && !GameState.IsUIOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var n = Available();
                if (n != null) Begin(n);
            }
            return;
        }
        inkReveal += Time.deltaTime * 55f;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close(false);
    }

    void Begin(BookNoteData n)
    {
        active = n; writing = true; finished = false; line = 0; inkReveal = 9999f;
        chosen = new string[n.lines.Length];
        GameState.IsUIOpen = true;
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("book_open", 0.8f);
    }

    void Choose(string sentence)
    {
        chosen[line] = sentence;
        line++;
        inkReveal = 0f;
        AudioManager.Play("pen_scratch", 0.55f, Random.Range(0.95f, 1.05f));
        if (line >= active.lines.Length) finished = true;
    }

    void Close(bool bind)
    {
        writing = false;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
        if (bind)
        {
            var story = StoryStateManager.Instance;
            // What he commits to paper is what he decides to believe: a line can set a flag.
            for (int i = 0; i < active.lines.Length; i++)
            {
                var l = active.lines[i];
                if (l.optionFlags == null) continue;
                int idx = System.Array.IndexOf(l.options, chosen[i]);
                if (idx >= 0 && idx < l.optionFlags.Length) story.SetFlag(l.optionFlags[idx]);
            }
            story.AddBook(active.id, active.title, active.Compose(chosen), active.spineColor);
            story.ChangeComposure(active.composureDelta);
            story.AddJournal("Thoughts", "My book: " + active.title, active.Compose(chosen), false);
            story.SetFlag(active.flagOnWritten);
            AudioManager.Play("book_close", 0.8f);
            if (stand != null) stand.Refresh(true);
        }
        else AudioManager.Play("book_close", 0.5f);
    }

    void OnGUI()
    {
        if (!writing)
        {
            if (lookingAt && !GameState.IsUIOpen)
            {
                var next = Available();
                string prompt = next != null ? "Click to write in your book" : "Your book. There is nothing more to write tonight.";
                GUI.Label(new Rect(Screen.width / 2 - 260, Screen.height - 45, 520, 30), prompt, PaperUtil.PromptStyle());
            }
            return;
        }

        GUI.depth = -10;
        float u = UIStyle.U;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.6f));
        Rect left, right;
        BookStand.DrawSpread(u, out left, out right);

        // Left page: the title and everything written so far, the newest sentence still wet.
        var titleSt = UIStyle.Text(Mathf.RoundToInt(28 * u), UIStyle.Ink, TextAnchor.UpperCenter, true);
        GUI.Label(new Rect(left.x, left.y, left.width, 44 * u), active.title, titleSt);
        // Everything before the newest sentence is dry ink; the newest one writes itself out.
        string before = active.opening ?? "";
        for (int i = 0; i < line - 1; i++) before += (i == 0 ? "\n\n" : " ") + chosen[i];
        string newest = line > 0 ? (line == 1 ? "\n\n" : " ") + chosen[line - 1] : "";
        int n = Mathf.Clamp(Mathf.FloorToInt(inkReveal), 0, newest.Length);
        string after = finished && !string.IsNullOrEmpty(active.closing) && n >= newest.Length ? "\n\n" + active.closing : "";
        string shown = before + newest.Substring(0, n) + "<color=#00000000>" + newest.Substring(n) + "</color>" + after;
        GUI.Label(new Rect(left.x, left.y + 56 * u, left.width, left.height - 56 * u), shown, UIStyle.Text(Mathf.RoundToInt(19 * u), UIStyle.Ink));

        // Right page: what comes next.
        var head = UIStyle.Text(Mathf.RoundToInt(13 * u), UIStyle.InkFaded);
        if (!finished)
        {
            GUI.Label(new Rect(right.x, right.y, right.width, 24 * u), "WHAT DO YOU WRITE NEXT?", head);
            float y = right.y + 40 * u;
            foreach (var opt in active.lines[line].options)
            {
                var st = UIStyle.Text(Mathf.RoundToInt(19 * u), UIStyle.Ink);
                float h = st.CalcHeight(new GUIContent(opt), right.width - 30 * u) + 22 * u;
                Rect r = new Rect(right.x, y, right.width, h);
                bool hover = r.Contains(Event.current.mousePosition);
                if (hover) UIStyle.Fill(r, new Color(UIStyle.Ink.r, UIStyle.Ink.g, UIStyle.Ink.b, 0.07f));
                UIStyle.Fill(new Rect(r.x, r.y + 11 * u, 2, h - 22 * u), new Color(UIStyle.Ink.r, UIStyle.Ink.g, UIStyle.Ink.b, hover ? 0.8f : 0.25f));
                GUI.Label(new Rect(r.x + 16 * u, r.y + 11 * u, r.width - 30 * u, h), opt, st);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Choose(opt);
                y += h + 10 * u;
            }
            GUI.Label(new Rect(right.x, right.yMax - 26 * u, right.width, 22 * u), (line + 1) + " of " + active.lines.Length + "      Esc to stop writing", head);
        }
        else
        {
            GUI.Label(new Rect(right.x, right.y, right.width, 24 * u), "THE NOTE IS FINISHED", head);
            if (PauseMenu.MenuButton(new Rect(right.x, right.y + 60 * u, right.width, 50 * u), "Bind it and stand it on the shelf", u)) Close(true);
            if (PauseMenu.MenuButton(new Rect(right.x, right.y + 120 * u, right.width, 50 * u), "Tear it out and start again", u))
            {
                line = 0; finished = false; chosen = new string[active.lines.Length];
                AudioManager.Play("paper_rustle", 0.7f);
            }
        }
    }
}
