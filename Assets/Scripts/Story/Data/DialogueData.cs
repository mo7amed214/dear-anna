using UnityEngine;

// One line of narration. "Dear Anna" deliberately has no dialogue box: a line is either
// Stanislav's own thought or a remembered voice, shown as a quiet subtitle (see
// DialogueManager), so the speaker is kept for the data, the log and the GDD, not for a
// name plate on screen.
[System.Serializable]
public class DialogueLine
{
    public string speaker = "Stanislav";
    [TextArea(2, 5)] public string text;
    public AudioClip voice;          // optional recorded line
    public string sfx;               // optional sound from Resources/SFX played as the line appears
    public float holdSeconds;        // 0 = automatic, from the length of the text
}

// One conversation / thought sequence = one asset (Assets > Create > Dear Anna > Dialogue).
// Story text lives here, never inside scripts, so it can be edited without touching code.
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dear Anna/Dialogue")]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] lines;

    // Set on StoryStateManager when the last line has been shown, e.g. "wokeFromDream".
    public string flagToSetWhenFinished;

    // Blocking sequences hold the player still (used for the waking moments); everything
    // else plays while the player keeps walking, the way a thought would.
    public bool blocking;

    // Optional journal entry recorded when the sequence finishes.
    public string journalCategory;
    public string journalTitle;
}
