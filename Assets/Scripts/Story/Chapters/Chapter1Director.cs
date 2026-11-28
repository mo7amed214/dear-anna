using System.Collections;
using UnityEngine;
using UnityEngine.Video;

// CHAPTER ONE -- "My Darling"
//
//   Title, Tolstoy's epigraph, and a short prologue (1909; the sentence; Siberia; Moscow).
//   Stanislav wakes on his back under the swaying chandelier and gets up. Anna's letter has
//   come under the door in the night. He answers her and the girls at the typewriter -- the
//   game's central choice is made here, in his own words: keep fighting, or come home --
//   then writes to his brother Nikolai, then begins writing his own story in the book.
//   He sleeps: the first nightmare plays (the corridor, the door marked DON'T OPEN, the
//   gun). He wakes with a jolt. He writes the dream down. Days pass. Yakov brings Anna's
//   answer -- which depends on his choice -- and a note that will not say why his letter to
//   Nikolai could not be delivered. He sleeps again, and the chapter closes.
public class Chapter1Director : ChapterDirector
{
    [Header("Prologue")]
    [TextArea(2, 5)] public string[] prologue;
    public Texture2D[] prologueImages;

    [Header("Room")]
    public Transform bedHead;
    public float bedYaw = 90f;
    public Transform standPoint;
    public DreamDoor bedroomDoor;

    [Header("Story beats")]
    public DialogueData wakeThought;          // left and right, left and right
    public DialogueData noticeLetterThought;
    public DialogueData afterNikolaiThought;
    public DialogueData afterBookThought;
    public VideoClip firstNightmare;
    public DialogueData afterNightmareThought;
    public DialogueData daysLaterThought;
    public DialogueData afterYakovThought;

    private bool sleeping;

    public override bool CanSleep => !sleeping &&
        ((Story.HasFlag("book1Written") && !Story.HasFlag("slept1")) ||
         (Story.HasFlag("yakovNote1Read") && !Story.HasFlag("ch1_complete")));

    protected override IEnumerator Run()
    {
        if (bedroomDoor != null) bedroomDoor.ResetClosed();
        AudioManager.SetAmbience("room", "winter_wind", 0.22f, 3f);

        if (!Story.HasFlag("ch1_introDone"))
        {
            yield return TitleCard();
            for (int i = 0; prologue != null && i < prologue.Length; i++)
                yield return TextCard(prologue[i], prologueImages != null && i < prologueImages.Length ? prologueImages[i] : null, 7f);
            StopTitleMusic(5f);

            // He wakes on his back, eyes on the ceiling. The chandelier sways.
            PlayerControl.Lock(this);
            LieInBed(bedHead, bedYaw);
            yield return new WaitForSeconds(0.8f);
            yield return ScreenFader.Fade(1f, 0.55f, 2.2f);
            yield return ScreenFader.Fade(0.55f, 0.9f, 0.5f);   // a slow blink
            yield return ScreenFader.Fade(0.9f, 0f, 2.6f);
            yield return Thought(wakeThought);
            yield return GetUp(2.4f, false, standPoint.position);
            PlayerControl.Unlock(this);
            HideHUD = false;
            Story.SetFlag("ch1_introDone");
            DialogueManager.Play(noticeLetterThought);
        }
        else
        {
            HideHUD = false;
            yield return ScreenFader.Fade(1f, 0f, 1.5f);
        }

        // Anna's letter -> his answer -> Nikolai -> the book (each handled by its own
        // object; the director only adds the thoughts that bridge them).
        yield return WaitForFlag("letterToNikolaiWritten");
        yield return WaitForQuiet();
        DialogueManager.Play(afterNikolaiThought);
        yield return WaitForFlag("book1Written");
        yield return WaitForQuiet();
        DialogueManager.Play(afterBookThought);

        // The first sleep is handled in Sleep(); wait for the nightmare to be over.
        yield return WaitForFlag("dream1Seen");

        // He writes the dream down before it fades.
        yield return WaitForFlag("book2Written");
        yield return WaitForQuiet(1.2f);

        // Days pass.
        PlayerControl.Lock(this);
        HideHUD = true;
        yield return ScreenFader.FadeTo(1f, 2f);
        yield return TextCard("Four days later.", null, 3.5f);
        Story.SetFlag("daysPassed");
        Story.ChangeComposure(4f);
        yield return ScreenFader.Fade(1f, 0f, 2f);
        HideHUD = false;
        PlayerControl.Unlock(this);
        DialogueManager.Play(daysLaterThought);

        // Yakov's knock, Anna's answer, Yakov's own note (LetterDelivery objects).
        yield return WaitForFlag("yakovNote1Read");
        yield return WaitForQuiet();
        DialogueManager.Play(afterYakovThought);
    }

    public override void Sleep()
    {
        if (!CanSleep) return;
        if (!Story.HasFlag("slept1")) StartCoroutine(FirstNightmare());
        else StartCoroutine(EndChapter());
    }

    IEnumerator FirstNightmare()
    {
        sleeping = true;
        PlayerControl.Lock(this);
        HideHUD = true;
        Story.SetFlag("slept1");
        AudioManager.Play("paper_rustle", 0.4f);
        yield return ScreenFader.FadeTo(1f, 1.8f);
        AudioManager.StopAllAmbience(1f);
        yield return new WaitForSeconds(1.2f);

        // The first dream: the corridor, DON'T OPEN, the gun.
        GameState.IsDreaming = true;
        yield return CutscenePlayer.Play(firstNightmare);
        GameState.IsDreaming = false;

        yield return WakeWithAJolt(bedHead, bedYaw, standPoint.position);
        Story.ChangeComposure(-22f);
        Story.AddJournal("Dreams", "The corridor", "A corridor of peeling paper and blood. Every door was painted with the same words: DON'T OPEN. I opened the last one. Someone was waiting behind it with a gun, and it went off.", true);
        AudioManager.SetAmbience("room", "winter_wind", 0.22f, 3f);
        HideHUD = false;
        PlayerControl.Unlock(this);
        yield return Thought(afterNightmareThought);
        Story.SetFlag("dream1Seen");
        sleeping = false;
    }

    IEnumerator EndChapter()
    {
        sleeping = true;
        PlayerControl.Lock(this);
        Story.SetFlag("ch1_complete");
        SceneLoader.TryLoadChapter(2, BuildRecap());
        yield break;
    }

    // The page between chapters is written from what the player actually did.
    string BuildRecap()
    {
        string choice = Story.HasFlag("choseFight")
            ? "Anna asked him whether he could fight much longer. He told her he could not stop now."
            : "Anna asked him whether he could fight much longer. He told her he wanted to come home.";
        return "Stanislav answered Anna and the girls, and wrote to his brother.\n\n" + choice +
               "\n\nYakov sent Anna's answer back up the Moscow line. The letter to Nikolai he kept, and would not say why.\n\nThat night, Stanislav dreamed again.";
    }
}
