using System.Collections.Generic;

// Moment-to-moment state the interaction scripts share. Anything that is *story* (what has
// happened, what has been read, what was chosen) lives in StoryStateManager instead, which
// survives scene changes; this class only answers "what is happening on screen right now".
public static class GameState
{
    [System.Serializable]
    public class LetterEntry
    {
        public string title;
        public string body;
        public bool incoming;
    }

    // True once the player has read Anna's opening letter -- now just a view of the story flag.
    public static bool AnnaLetterRead
    {
        get => StoryStateManager.Has("annaLetter1Read");
        set { if (value) StoryStateManager.Set("annaLetter1Read"); }
    }

    // True whenever a full-screen paper UI (a letter, the archive, the typewriter, a book)
    // is open, so other interactions don't fire underneath it at the same time.
    public static bool IsUIOpen = false;

    // True while Stanislav is inside a dream (the chandelier flickers, the door stands open,
    // the waking-life objects -- typewriter, gramophone, letters -- stop responding).
    public static bool IsDreaming = false;

    // Every letter read or sent so far, for the correspondence archive (L). Persists across
    // chapters; StoryStateManager clears it for a new game and saves it in chapter snapshots.
    public static List<LetterEntry> Archive = new List<LetterEntry>();
}
