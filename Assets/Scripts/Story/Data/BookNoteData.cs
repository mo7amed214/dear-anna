using System.Text;
using UnityEngine;

[System.Serializable]
public class BookLine
{
    public string[] options;          // the player picks one sentence for this line
    public string[] optionFlags;      // optional: a story flag per option, set when the book is bound
}

// One of the little books Stanislav writes alongside his letters -- his own story, a
// note at a time. Written at the writing book on the desk (BookWriter), then bound and
// stood on the book stand (BookStand) where it can be taken down and read again.
[CreateAssetMenu(fileName = "NewBook", menuName = "Dear Anna/Book Note")]
public class BookNoteData : ScriptableObject
{
    public string id;
    public string title;
    public string[] requiredFlags;    // offered at the desk once these are set
    [TextArea(2, 6)] public string opening;
    public BookLine[] lines;
    [TextArea(2, 6)] public string closing;
    public string flagOnWritten;
    public int spineColor;            // index into BookStand's spine palette
    public float composureDelta = 6f; // writing steadies him

    public string Compose(string[] chosen)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(opening)) sb.Append(opening).Append("\n\n");
        for (int i = 0; i < lines.Length; i++)
        {
            string s = (chosen != null && i < chosen.Length) ? chosen[i] : null;
            sb.Append(string.IsNullOrEmpty(s) ? "..." : s).Append(i < lines.Length - 1 ? " " : "");
        }
        if (!string.IsNullOrEmpty(closing)) sb.Append("\n\n").Append(closing);
        return sb.ToString();
    }

    // The first option of every line -- used when a chapter is started from the menu
    // without having written this book in play.
    public string ComposeDefault()
    {
        var chosen = new string[lines.Length];
        for (int i = 0; i < lines.Length; i++) chosen[i] = lines[i].options.Length > 0 ? lines[i].options[0] : "";
        return Compose(chosen);
    }
}
