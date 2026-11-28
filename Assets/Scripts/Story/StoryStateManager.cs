using System;
using System.Collections.Generic;
using UnityEngine;

// The single source of truth for where the story is.
//
// Every narrative system talks to this one object instead of to each other:
//   * triggers, letters, the typewriter and the book SET flags ("annaLetter1Read")
//   * doors, the bed, objectives and chapter directors READ flags to decide what happens next
//   * ObjectiveManager and the HUD LISTEN to OnFlagSet to refresh themselves
//
// It also owns everything else that must survive a scene change: the inventory (items
// kept, each with lore text), the journal (story discoveries), the books Stanislav has
// written, the correspondence archive and his composure (the game's status meter).
//
// It is created automatically before the first scene loads (see Bootstrap) and marked
// DontDestroyOnLoad, so story progress carries from chapter to chapter.
public class StoryStateManager : MonoBehaviour
{
    public static StoryStateManager Instance { get; private set; }

    // ---------------------------------------------------------------- events
    public event Action<string> OnFlagSet;        // a story flag became true
    public event Action OnStateChanged;           // inventory / journal / books / composure changed
    public event Action<string> OnNotification;   // short toast for the HUD ("Added to inventory: ...")

    // ---------------------------------------------------------------- state
    private readonly HashSet<string> flags = new HashSet<string>();
    private readonly List<string> items = new List<string>();
    private readonly List<JournalEntry> journal = new List<JournalEntry>();
    private readonly List<WrittenBook> books = new List<WrittenBook>();

    public float Composure { get; private set; } = 60f;   // 0 = breaking down, 100 = steady
    public int CurrentChapter { get; private set; }
    public bool SessionStarted { get; private set; }       // false until a chapter has begun

    public IReadOnlyList<string> Items => items;
    public IReadOnlyList<JournalEntry> Journal => journal;
    public IReadOnlyList<WrittenBook> Books => books;

    [Serializable]
    public class JournalEntry
    {
        public string category;   // "People", "Memories", "Events", "Dreams"
        public string title;
        [TextArea] public string body;
    }

    [Serializable]
    public class WrittenBook
    {
        public string id;
        public string title;
        [TextArea] public string body;
        public int spineColor;
    }

    // Everything above, in a form JsonUtility can write to PlayerPrefs. A snapshot is
    // taken at the start of every chapter so the menu can replay any chapter the player
    // has reached, with the choices they actually made.
    [Serializable]
    private class Snapshot
    {
        public List<string> flags = new List<string>();
        public List<string> items = new List<string>();
        public List<JournalEntry> journal = new List<JournalEntry>();
        public List<WrittenBook> books = new List<WrittenBook>();
        public List<GameState.LetterEntry> archive = new List<GameState.LetterEntry>();
        public float composure;
    }

    private const string UnlockedKey = "DearAnna_UnlockedChapter";
    private const string SnapshotKey = "DearAnna_ChapterSnapshot_";

    // ---------------------------------------------------------------- lifetime
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        // One persistent "StoryRuntime" object carries every story-wide manager.
        var go = new GameObject("StoryRuntime");
        go.AddComponent<StoryStateManager>();
        go.AddComponent<AudioManager>();
        go.AddComponent<ScreenFader>();
        go.AddComponent<DialogueManager>();
        go.AddComponent<ObjectiveManager>();
        go.AddComponent<StoryHUD>();
        go.AddComponent<InventoryJournalUI>();
        go.AddComponent<SceneLoader>();
        go.AddComponent<PauseMenu>();
        go.AddComponent<CutscenePlayer>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ---------------------------------------------------------------- flags
    public void SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return;
        if (flags.Add(flag)) OnFlagSet?.Invoke(flag);
    }

    public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    // True when every listed flag is set (an empty/null list counts as "no requirement").
    public bool HasAll(IEnumerable<string> required)
    {
        if (required == null) return true;
        foreach (var f in required) if (!string.IsNullOrEmpty(f) && !flags.Contains(f)) return false;
        return true;
    }

    // True when at least one listed flag is set.
    public bool HasAny(IEnumerable<string> list)
    {
        if (list == null) return false;
        foreach (var f in list) if (!string.IsNullOrEmpty(f) && flags.Contains(f)) return true;
        return false;
    }

    // Static shorthands so call sites stay short: StoryStateManager.Has("hasKey")
    public static bool Has(string flag) => Instance != null && Instance.HasFlag(flag);
    public static void Set(string flag) { if (Instance != null) Instance.SetFlag(flag); }

    // ---------------------------------------------------------------- inventory
    public void AddItem(string itemId, bool notify = true)
    {
        if (string.IsNullOrEmpty(itemId) || items.Contains(itemId)) return;
        items.Add(itemId);
        var data = ItemData.Load(itemId);
        if (notify) Notify("Kept: " + (data != null ? data.displayName : itemId));
        OnStateChanged?.Invoke();
    }

    public bool HasItem(string itemId) => items.Contains(itemId);

    // ---------------------------------------------------------------- journal
    public void AddJournal(string category, string title, string body, bool notify = true)
    {
        if (string.IsNullOrEmpty(title)) return;
        foreach (var e in journal) if (e.title == title) return;
        journal.Add(new JournalEntry { category = category, title = title, body = body });
        if (notify) Notify("Journal: " + title);
        OnStateChanged?.Invoke();
    }

    // ---------------------------------------------------------------- books
    public void AddBook(string id, string title, string body, int spineColor)
    {
        books.RemoveAll(b => b.id == id);
        books.Add(new WrittenBook { id = id, title = title, body = body, spineColor = spineColor });
        Notify("A new book stands on your shelf: " + title);
        OnStateChanged?.Invoke();
    }

    // ---------------------------------------------------------------- composure
    // Composure is Stanislav's nerves -- the neurasthenia the story is about. It drives the
    // HUD's heartbeat indicator, the screen vignette and the heartbeat audio.
    public void ChangeComposure(float delta)
    {
        Composure = Mathf.Clamp(Composure + delta, 0f, 100f);
        OnStateChanged?.Invoke();
    }

    public void Notify(string message) => OnNotification?.Invoke(message);

    // ---------------------------------------------------------------- chapters
    public static int UnlockedChapter => PlayerPrefs.GetInt(UnlockedKey, 1);

    // Wipes the whole story -- called by "Begin" on the main menu.
    public void NewGame()
    {
        flags.Clear(); items.Clear(); journal.Clear(); books.Clear();
        GameState.Archive.Clear();
        GameState.IsUIOpen = false;
        GameState.IsDreaming = false;
        Composure = 60f;
        CurrentChapter = 0;
        SessionStarted = false;
    }

    // Called by a ChapterDirector as its scene starts. If the player arrived here without
    // playing the earlier chapters (chapter select, or pressing Play in the editor on a
    // chapter scene) the state is filled in from the saved snapshot or, failing that, from
    // a canonical default playthrough -- so a chapter never starts with missing story.
    public void BeginChapter(int chapter)
    {
        bool arrivedCold = !SessionStarted || (chapter > 1 && !HasFlag("ch" + (chapter - 1) + "_complete"));
        if (arrivedCold)
        {
            if (chapter == 1) NewGame();
            else if (!LoadSnapshot(chapter)) ApplyDefaults(chapter);
        }
        SessionStarted = true;
        CurrentChapter = chapter;
        GameState.IsUIOpen = false;
        GameState.IsDreaming = false;
        SaveSnapshot(chapter);
        if (chapter > UnlockedChapter) { PlayerPrefs.SetInt(UnlockedKey, chapter); PlayerPrefs.Save(); }
        SetFlag("ch" + chapter + "_started");
    }

    // Restarting a chapter from the pause menu rolls back to how it began.
    public void RestoreChapterStart(int chapter)
    {
        if (chapter == 1) NewGame();
        else if (!LoadSnapshot(chapter)) ApplyDefaults(chapter);
        SessionStarted = true;
        CurrentChapter = chapter;
    }

    void SaveSnapshot(int chapter)
    {
        var s = new Snapshot { composure = Composure };
        s.flags.AddRange(flags);
        s.flags.Remove("ch" + chapter + "_started");
        s.items.AddRange(items);
        s.journal.AddRange(journal);
        s.books.AddRange(books);
        s.archive.AddRange(GameState.Archive);
        PlayerPrefs.SetString(SnapshotKey + chapter, JsonUtility.ToJson(s));
        PlayerPrefs.Save();
    }

    bool LoadSnapshot(int chapter)
    {
        string json = PlayerPrefs.GetString(SnapshotKey + chapter, "");
        if (string.IsNullOrEmpty(json)) return false;
        var s = JsonUtility.FromJson<Snapshot>(json);
        if (s == null) return false;
        NewGame();
        foreach (var f in s.flags) flags.Add(f);
        items.AddRange(s.items);
        journal.AddRange(s.journal);
        books.AddRange(s.books);
        GameState.Archive.AddRange(s.archive);
        Composure = s.composure;
        SessionStarted = true;
        OnStateChanged?.Invoke();
        return true;
    }

    // A canonical playthrough up to the start of the given chapter, built from the same
    // story assets the chapters themselves use (Resources/Story/...).
    void ApplyDefaults(int chapter)
    {
        NewGame();
        if (chapter >= 2)
        {
            foreach (var f in new[] { "ch1_started", "ch1_introDone", "annaLetter1Read", "reply1Sent", "choseHome",
                                      "letterToNikolaiWritten", "book1Written", "slept1", "dream1Seen", "book2Written",
                                      "daysPassed", "annaLetter2Read", "yakovNote1Read", "ch1_complete" })
                flags.Add(f);
            AddDefaultLetter("Letters/Letter1_Anna");
            AddDefaultLetter("Letters/Letter2_Anna_Home");
            AddDefaultLetter("Letters/Note1_Yakov");
            foreach (var id in new[] { "anna_letter_1", "anna_letter_2", "yakov_note_1" }) items.Add(id);
            AddDefaultBook("Books/Book1_TheWriter");
            AddDefaultBook("Books/Book2_TheCorridor");
            Composure = 45f;
        }
        if (chapter >= 3)
        {
            foreach (var f in new[] { "ch2_started", "enteredPalace", "safeTried", "wakeUpSeen", "reachedDoor",
                                      "wokeFromPalace", "yakovNote2Read", "book4Written", "facedTruth", "ch2_complete" })
                flags.Add(f);
            AddDefaultLetter("Letters/Note2_Yakov");
            items.Add("yakov_note_2");
            Composure = 30f;
        }
        SessionStarted = true;
        OnStateChanged?.Invoke();
    }

    void AddDefaultLetter(string path)
    {
        var l = Resources.Load<LetterData>("Story/" + path);
        if (l != null) GameState.Archive.Add(new GameState.LetterEntry { title = l.title, body = l.body, incoming = true });
    }

    void AddDefaultBook(string path)
    {
        var b = Resources.Load<BookNoteData>("Story/" + path);
        if (b != null) books.Add(new WrittenBook { id = b.id, title = b.title, body = b.ComposeDefault(), spineColor = b.spineColor });
    }
}
