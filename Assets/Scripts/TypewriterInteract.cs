using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// The typewriter on the writing desk: where Stanislav answers his letters.
//
// It holds a list of ReplyLetterData assets and offers the first one whose required flags
// are set and which hasn't been posted yet -- so the same machine writes to Anna and the
// girls, then to Nikolai, as the story reaches each letter. Each blank is filled by picking
// one of its options; an option can set a story flag, which is how the central choice of
// the game (keep fighting, or come home) is made in Stanislav's own words.
public class TypewriterInteract : MonoBehaviour
{
    public float interactDistance = 2.5f;
    public ReplyLetterData[] replies;

    private bool isWriting;
    private bool lookingAtTypewriter;
    private int currentBlank;
    private string[] chosen;
    private bool posted;
    private Vector2 scroll;
    private ReplyLetterData active;
    private GameState.LetterEntry sentEntry;

    // The letter the typewriter would open right now, or null if there's nothing to write.
    ReplyLetterData Available()
    {
        var story = StoryStateManager.Instance;
        if (story == null || replies == null) return null;
        foreach (var r in replies)
        {
            if (r == null) continue;
            if (!string.IsNullOrEmpty(r.flagOnPosted) && story.HasFlag(r.flagOnPosted)) continue;
            if (story.HasAll(r.requiredFlags)) return r;
        }
        return null;
    }

    void Update()
    {
        // It's a dream -- you can't sit down and write a letter in it.
        if (GameState.IsDreaming) { lookingAtTypewriter = false; return; }

        if (!isWriting)
        {
            lookingAtTypewriter = Gaze.IsLookingAt(this, interactDistance);
            if (lookingAtTypewriter && !GameState.IsUIOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var r = Available();
                if (r != null) StartWriting(r);
            }
        }

        if (isWriting && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            StopWriting();
        }
    }

    void StartWriting(ReplyLetterData reply)
    {
        active = reply;
        isWriting = true;
        GameState.IsUIOpen = true;
        currentBlank = 0;
        posted = false;
        chosen = new string[active.blanks.Length];
        scroll = Vector2.zero;
        sentEntry = null;

        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("paper_rustle", 0.6f);
    }

    void StopWriting()
    {
        isWriting = false;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);

        // The letter only counts as sent once it has actually been folded away posted --
        // the flag (and the thought that follows) wait until the page is out of the machine.
        if (posted && active != null)
        {
            var story = StoryStateManager.Instance;
            if (story != null && !story.HasFlag(active.flagOnPosted))
            {
                // The choices that matter are recorded only once the letter is really sent,
                // so "Start again" can never leave two contradicting decisions behind.
                for (int b = 0; b < active.blanks.Length; b++)
                {
                    var blank = active.blanks[b];
                    if (blank.optionFlags == null) continue;
                    int idx = System.Array.IndexOf(blank.options, chosen[b]);
                    if (idx >= 0 && idx < blank.optionFlags.Length) story.SetFlag(blank.optionFlags[idx]);
                }
                story.ChangeComposure(active.composureDelta);
                story.SetFlag(active.flagOnPosted);
                if (active.thoughtAfterPosting != null) DialogueManager.Play(active.thoughtAfterPosting);
            }
        }
    }

    void ChooseOption(int optionIndex)
    {
        var blank = active.blanks[currentBlank];
        chosen[currentBlank] = blank.options[optionIndex];

        // A burst of keys for the words just typed.
        int keys = Mathf.Clamp(chosen[currentBlank].Length / 6, 3, 9);
        for (int i = 0; i < keys; i++) Invoke(nameof(KeyClick), i * 0.06f);

        currentBlank++;
        if (currentBlank >= active.blanks.Length)
        {
            posted = true;
            scroll = Vector2.zero;
            Invoke(nameof(Bell), keys * 0.06f + 0.1f);

            if (sentEntry == null)
            {
                sentEntry = new GameState.LetterEntry { title = active.title, incoming = false };
                GameState.Archive.Add(sentEntry);
            }
            sentEntry.body = BuildSentence();
        }
    }

    void KeyClick() => AudioManager.Play("typewriter_key", 0.55f, Random.Range(0.92f, 1.08f));
    void Bell() => AudioManager.Play("typewriter_bell", 0.45f);

    void RestartLetter()
    {
        currentBlank = 0;
        posted = false;
        chosen = new string[active.blanks.Length];
        scroll = Vector2.zero;
        AudioManager.Play("paper_rustle", 0.6f);
    }

    string BuildSentence()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < active.segments.Length; i++)
        {
            sb.Append(active.segments[i]);
            if (i < active.blanks.Length)
            {
                sb.Append(chosen[i] != null ? chosen[i] : "_____");
            }
        }
        return sb.ToString();
    }

    void OnGUI()
    {
        PaperUtil.EnsureNoScrollbarHover();
        if (!isWriting)
        {
            if (lookingAtTypewriter && !GameState.IsUIOpen)
            {
                var r = Available();
                string prompt = r != null ? r.typewriterPrompt : "There is nothing to write just now";
                GUI.Label(new Rect(Screen.width / 2 - 220, Screen.height - 45, 440, 30), prompt, PaperUtil.PromptStyle());
            }
            return;
        }

        GUI.depth = -10;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
        float panelWidth = 680f;
        float panelHeight = 600f;
        Rect panel = new Rect(Screen.width / 2 - panelWidth / 2, Screen.height / 2 - panelHeight / 2, panelWidth, panelHeight);
        UIStyle.PaperPanel(panel);
        GUI.Label(new Rect(panel.x + 35, panel.y + 16, panel.width - 70, 26), active.title, PaperUtil.GreetingStyle(19));

        if (posted)
        {
            // Holding the finished letter, the same full way Anna's letter is held and read.
            Rect viewRect = new Rect(panel.x + 35, panel.y + 50, panel.width - 70, panel.height - 150);
            GUIStyle bodyStyle = PaperUtil.InkStyle(17);
            string fullText = BuildSentence();
            float textHeight = bodyStyle.CalcHeight(new GUIContent(fullText), viewRect.width - 20);
            Rect contentRect = new Rect(0, 0, viewRect.width - 20, Mathf.Max(viewRect.height, textHeight + 20));
            scroll = GUI.BeginScrollView(viewRect, scroll, contentRect);
            GUI.Label(new Rect(0, 0, contentRect.width, contentRect.height), fullText, bodyStyle);
            GUI.EndScrollView();

            GUI.Label(new Rect(panel.x + 35, panel.y + panel.height - 90, panel.width - 70, 20), "Finished. Once it is folded away, Yakov will carry it.", PaperUtil.HintStyle());

            if (PaperUtil.FlatButton(new Rect(panel.x + panel.width / 2f - 160, panel.y + panel.height - 55, 150, 36), "Start again"))
            {
                RestartLetter();
            }
            if (PaperUtil.FlatButton(new Rect(panel.x + panel.width / 2f + 10, panel.y + panel.height - 55, 150, 36), "Fold it away"))
            {
                StopWriting();
            }
        }
        else
        {
            Rect viewRect = new Rect(panel.x + 35, panel.y + 50, panel.width - 70, 300);
            GUIStyle draftStyle = PaperUtil.InkStyle(17);
            string draftText = BuildSentence();
            float draftHeight = draftStyle.CalcHeight(new GUIContent(draftText), viewRect.width - 20);
            Rect contentRect = new Rect(0, 0, viewRect.width - 20, Mathf.Max(viewRect.height, draftHeight + 20));
            // Keep the line being written in view as the letter grows.
            scroll.y = Mathf.Max(0f, draftHeight - viewRect.height + 20);
            scroll = GUI.BeginScrollView(viewRect, scroll, contentRect);
            GUI.Label(new Rect(0, 0, contentRect.width, contentRect.height), draftText, draftStyle);
            GUI.EndScrollView();

            float belowY = panel.y + 370;
            UIStyle.Rule(new Rect(panel.x + 35, belowY - 8, panel.width - 70, 1));
            GUI.Label(new Rect(panel.x + 35, belowY, panel.width - 70, 20), "Choose the words:", PaperUtil.HintStyle());

            string[] opts = active.blanks[currentBlank].options;
            float gap = 12f;
            float buttonWidth = (panel.width - 70f - gap * (opts.Length - 1)) / opts.Length;
            for (int i = 0; i < opts.Length; i++)
            {
                Rect btn = new Rect(panel.x + 35 + i * (buttonWidth + gap), belowY + 25, buttonWidth, 96);
                if (PaperUtil.FlatButton(btn, opts[i]))
                {
                    ChooseOption(i);
                }
            }

            GUI.Label(new Rect(panel.x + 35, belowY + 132, panel.width - 70, 20),
                string.Format("{0} of {1}", currentBlank + 1, active.blanks.Length), PaperUtil.HintStyle());
        }
    }
}
