using System.Collections;
using UnityEngine;

// CHAPTER TWO -- "The Dream Palace"
//
//   He wakes into the dream: the chandelier swings and stutters, and the bedroom door --
//   always shut -- opens on its own onto a hall that was never part of the tenement: his
//   memory palace, hung with the people and days he keeps (Anna, the girls, his mother,
//   Nikolai, the sentence, Siberia). At its far end stands his father's safe. When he tries
//   it, the lights die; when they return, ПРОСЫПАЙСЯ -- wake up -- is written over every
//   wall, and the dark chases him back to the bedroom door, which slams behind him.
//   He wakes in his real bed. Yakov's second note comes under the door: the letters to
//   Nikolai cannot be delivered, because Stanislav was the one who found him. The answer is
//   in the safe. He sleeps again to open it.
public class Chapter2Director : ChapterDirector
{
    [Header("Room")]
    public Transform bedHead;
    public float bedYaw = 90f;
    public Transform standPoint;
    public DreamDoor bedroomDoor;
    public ChandelierFlicker chandelierFlicker;
    public ChandelierSway chandelierSway;

    [Header("Dream")]
    public DreamEscapeSequence escape;
    public NarrativeTrigger safeTrigger;
    public GameObject[] dreamOnly;             // things that exist only while dreaming
    public DialogueData openingThought;
    public DialogueData afterWakingThought;
    public DialogueData afterYakovThought;

    private bool sleeping;

    // He must first write down what Yakov told him -- and, in writing it, decide whether he
    // believes it (facedTruth / deniedTruth, set by the book).
    public override bool CanSleep => !sleeping && Story.HasFlag("book4Written") && !Story.HasFlag("ch2_complete");

    protected override IEnumerator Run()
    {
        if (bedroomDoor != null) bedroomDoor.ResetClosed();
        escape.OnEscaped += () => StartCoroutine(AfterEscape());
        if (safeTrigger != null) safeTrigger.onTriggered.AddListener(escape.Begin);

        if (!Story.HasFlag("enteredPalace"))
        {
            yield return TitleCard();
            StopTitleMusic(3f);

            // Into the dream.
            GameState.IsDreaming = true;
            SetDreamOnly(true);
            if (chandelierFlicker != null) chandelierFlicker.enabled = true;
            if (chandelierSway != null) chandelierSway.Swing(10f);
            AudioManager.SetAmbience("dread", "dream_drone", 0.45f, 4f);
            PlayerControl.Lock(this);
            LieInBed(bedHead, bedYaw);
            yield return ScreenFader.Fade(1f, 0f, 3f);
            yield return new WaitForSeconds(0.6f);
            if (bedroomDoor != null) bedroomDoor.Open();
            yield return new WaitForSeconds(1.2f);
            yield return GetUp(2.2f, false, standPoint.position);
            PlayerControl.Unlock(this);
            HideHUD = false;
            Story.SetFlag("dream2Begun");
            DialogueManager.Play(openingThought);
        }

        // The hall, the paintings, the safe: driven by NarrativeTriggers and the escape.
        yield return WaitForFlag("wokeFromPalace");
        yield return WaitForFlag("yakovNote2Read");
        yield return WaitForQuiet();
        DialogueManager.Play(afterYakovThought);
    }

    void SetDreamOnly(bool on)
    {
        if (dreamOnly == null) return;
        foreach (var g in dreamOnly) if (g != null) g.SetActive(on);
    }

    // The door has slammed and the screen is black: wake in the real room.
    IEnumerator AfterEscape()
    {
        HideHUD = true;
        GameState.IsDreaming = false;
        SetDreamOnly(false);
        if (chandelierFlicker != null) chandelierFlicker.enabled = false;
        if (chandelierSway != null) chandelierSway.Swing(5f);
        if (bedroomDoor != null) bedroomDoor.ResetClosed();
        Story.SetFlag("escapedPalace");

        yield return WakeWithAJolt(bedHead, bedYaw, standPoint.position);
        AudioManager.SetAmbience("room", "winter_wind", 0.22f, 3f);
        Story.AddJournal("Dreams", "The palace of things I keep", "A hall I have never stood in, hung with everything I own of my life. My father's safe at the end of it. When I touched it the lights went out, and when they came back the walls were shouting at me in red: wake up, wake up, wake up.", true);
        HideHUD = false;
        yield return Thought(afterWakingThought);
        Story.SetFlag("wokeFromPalace");
    }

    public override void Sleep()
    {
        if (!CanSleep) return;
        sleeping = true;
        Story.SetFlag("ch2_complete");
        string recap = "In the dream, his father's safe would not open, and the walls told him to wake.\n\n" +
                       "Yakov's note said what Stanislav had not let himself remember: that he was the one who found Nikolai.\n\n" +
                       (Story.HasFlag("deniedTruth")
                           ? "He wrote in his book that Yakov was wrong. Kolya was on Vasilievsky, and busy. "
                           : "He wrote in his book that Yakov was right, and that he would open the safe. ") +
                       "He lay down to dream.";
        SceneLoader.TryLoadChapter(3, recap);
    }
}
