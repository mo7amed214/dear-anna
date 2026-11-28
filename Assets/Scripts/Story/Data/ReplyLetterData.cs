using UnityEngine;

// One blank in a letter Stanislav writes at the typewriter: the player picks one of the
// options. An option can also set a story flag -- that is how the game's meaningful choice
// ("keep fighting" or "come home") is recorded and read back later in the story.
[System.Serializable]
public class ReplyBlank
{
    public string[] options;
    public string[] optionFlags;     // same length as options; empty string = no flag
}

// A letter Stanislav writes (Assets > Create > Dear Anna > Reply Letter). The passage is
// split around each blank: segments.Length == blanks.Length + 1.
[CreateAssetMenu(fileName = "NewReply", menuName = "Dear Anna/Reply Letter")]
public class ReplyLetterData : ScriptableObject
{
    public string id;
    public string title = "To Anna";
    public string typewriterPrompt = "Click the typewriter to answer Anna";
    [TextArea(3, 12)] public string[] segments;
    public ReplyBlank[] blanks;

    public string[] requiredFlags;   // the typewriter offers this letter only once these are set
    public string flagOnPosted;
    public float composureDelta;
    public DialogueData thoughtAfterPosting;
}
