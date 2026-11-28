using UnityEngine;

// A letter Stanislav receives -- the game's real "conversations". Read through
// LetterReaderUI, archived in the correspondence (L), and kept in the inventory.
[CreateAssetMenu(fileName = "NewLetter", menuName = "Dear Anna/Letter")]
public class LetterData : ScriptableObject
{
    public string id;
    public string title = "From Anna";
    [TextArea(12, 40)] public string body;

    // Left half of the reading panel: the handwritten original. Right half: the parchment
    // the English text is written over. Leave the scan empty for a single centred page.
    public Texture2D handwrittenScan;
    public Texture2D parchment;
    public bool handwrittenFont = true;      // Anna/Yakov write by hand; official papers do not

    public AudioClip[] voiceParts;           // optional voice-over, played in order

    public string flagOnRead;                // set when the letter is folded away
    public string itemId;                    // added to the inventory when picked up
    public float composureDelta;             // how the letter steadies (or shakes) him
    public DialogueData thoughtAfterReading; // Stanislav's reaction once it's folded away

    // People, places and events this letter introduces -- written into the journal once read.
    public JournalSeed[] journal;
}

[System.Serializable]
public class JournalSeed
{
    public string category = "People";
    public string title;
    [TextArea(2, 6)] public string body;

    public static void AddAll(JournalSeed[] seeds)
    {
        var s = StoryStateManager.Instance;
        if (s == null || seeds == null) return;
        foreach (var j in seeds) s.AddJournal(j.category, j.title, j.body, false);
        if (seeds.Length > 0) s.Notify("Journal updated");
    }
}
