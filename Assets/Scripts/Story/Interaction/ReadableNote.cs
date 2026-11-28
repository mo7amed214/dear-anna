using UnityEngine;
using UnityEngine.InputSystem;

// A document lying in the world that is read where it lies -- Nikolai's note on the
// floor beside him. Look at it, press E, and it opens in the same reader as every letter;
// folding it away archives it and sets its flag.
public class ReadableNote : MonoBehaviour
{
    public LetterData letter;
    public string[] requiredFlags;
    public string prompt = "Press E to read";
    public float interactDistance = 2.2f;

    private bool looking, reading, read;
    private readonly LetterReaderUI.ReaderState reader = new LetterReaderUI.ReaderState();

    public bool HasBeenRead => read;

    void Update()
    {
        if (letter == null) return;
        if (reading)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            return;
        }
        looking = false;
        if (GameState.IsUIOpen || (StoryStateManager.Instance != null && !StoryStateManager.Instance.HasAll(requiredFlags))) return;
        looking = Gaze.IsLookingAt(this, interactDistance, 0.12f);
        if (looking && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Open();
    }

    void Open()
    {
        reading = true;
        GameState.IsUIOpen = true;
        LetterReaderUI.ResetReveal(reader);
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("paper_rustle", 0.8f);
        StoryStateManager.Instance?.AddItem(letter.itemId);
    }

    void Close()
    {
        reading = false;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
        AudioManager.Play("paper_rustle", 0.6f);
        if (!read)
        {
            read = true;
            GameState.Archive.Add(new GameState.LetterEntry { title = letter.title, body = letter.body, incoming = true });
            var s = StoryStateManager.Instance;
            if (s != null) { s.ChangeComposure(letter.composureDelta); JournalSeed.AddAll(letter.journal); s.SetFlag(letter.flagOnRead); }
            if (letter.thoughtAfterReading != null) DialogueManager.Play(letter.thoughtAfterReading);
        }
    }

    void OnGUI()
    {
        if (reading)
        {
            GUI.depth = -10;
            PaperUtil.EnsureNoScrollbarHover();
            LetterReaderUI.Draw(reader, letter.title, letter.body, letter.handwrittenScan, letter.parchment, letter.handwrittenFont);
            return;
        }
        if (looking && !GameState.IsUIOpen)
            GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height - 45, 400, 30), prompt, PaperUtil.PromptStyle());
    }
}
