using System.Collections;
using UnityEngine;

// CHAPTER THREE -- "Nikolai"
//
//   The last dream. The hall again, darker. This time the safe opens. Inside: a revolver and a folded note. When he touches the note the palace
//   is gone and he is standing in his brother's room -- the room he found in October and has
//   refused to remember since. Nikolai lies on the floor. Everything is grey but the blood.
//   The note is beside him. He reads it.
//   He wakes at dawn, and for the first time the chandelier is still. He writes to Anna one
//   last time; what he writes, and how the story ends, follows the choice he made in the
//   first chapter -- keep fighting, or come home.
public class Chapter3Director : ChapterDirector
{
    [Header("Room")]
    public Transform bedHead;
    public float bedYaw = 90f;
    public Transform standPoint;
    public DreamDoor bedroomDoor;
    public ChandelierFlicker chandelierFlicker;
    public ChandelierSway chandelierSway;
    public GameObject[] dreamOnly;

    [Header("The safe")]
    public DreamEscapeSequence writing;          // only used to make sure no red writing is left over
    public NarrativeTrigger safeTrigger;
    public Transform safeDoor;                   // the safe model's door, swung about its hinge edge
    public float safeDoorAngle = 105f;
    public GameObject safeContents;              // the revolver and the note, hidden until it opens
    public NarrativeTrigger noteInSafe;

    [Header("Nikolai's room")]
    public Transform nikolaiRoomSpawn;
    public ReadableNote nikolaiNote;

    [Header("Story beats")]
    public DialogueData openingThought;
    public DialogueData safeOpenThought;
    public DialogueData arrivalThought;
    public DialogueData rememberingThought;
    public DialogueData dawnThought;
    public DialogueData afterFinalLetterThought;
    [TextArea(3, 8)] public string endingHome;
    [TextArea(3, 8)] public string endingFight;

    [Header("If he gave in to the sickness (deniedTruth)")]
    // He does not see his brother. He sees an untidy room, and tidies it; the player sees
    // the body the whole time. The third ending.
    public DialogueData derangedArrival;
    public DialogueData derangedDone;
    public CleanableStain[] stains;
    [TextArea(3, 8)] public string endingDeranged;

    protected override IEnumerator Run()
    {
        if (bedroomDoor != null) bedroomDoor.ResetClosed();
        if (safeContents != null) safeContents.SetActive(false);
        if (safeTrigger != null) safeTrigger.onTriggered.AddListener(() => StartCoroutine(OpenSafe()));
        if (noteInSafe != null) noteInSafe.onTriggered.AddListener(() => StartCoroutine(IntoNikolaisRoom()));

        yield return TitleCard();
        StopTitleMusic(3f);

        GameState.IsDreaming = true;
        SetDreamOnly(true);
        if (chandelierFlicker != null) chandelierFlicker.enabled = true;
        if (chandelierSway != null) chandelierSway.Swing(12f);
        AudioManager.SetAmbience("dread", "dream_drone", 0.5f, 4f);
        PlayerControl.Lock(this);
        LieInBed(bedHead, bedYaw);
        yield return ScreenFader.Fade(1f, 0f, 3f);
        if (bedroomDoor != null) bedroomDoor.Open();
        yield return new WaitForSeconds(1.2f);
        yield return GetUp(2.2f, false, standPoint.position);
        PlayerControl.Unlock(this);
        HideHUD = false;
        DialogueManager.Play(openingThought);

        // The note is read in Nikolai's room; then he remembers, and wakes.
        yield return WaitForFlag("inNikolaiRoom");
        if (Story.HasFlag("deniedTruth")) { yield return Deranged(); yield break; }
        yield return WaitForFlag("nikolaiNoteRead");
        yield return WaitForQuiet(0.4f);
        PlayerControl.Lock(this);
        yield return Thought(rememberingThought);
        AudioManager.StopAllAmbience(3f);
        yield return ScreenFader.FadeTo(1f, 3f, Color.white);
        yield return new WaitForSeconds(1.5f);

        // Dawn. The real room. The chandelier has stopped.
        GameState.IsDreaming = false;
        SetDreamOnly(false);
        if (writing != null) writing.ClearWriting();
        if (chandelierFlicker != null) chandelierFlicker.enabled = false;
        if (chandelierSway != null) chandelierSway.Settle(6f);
        if (bedroomDoor != null) bedroomDoor.ResetClosed();
        LieInBed(bedHead, bedYaw);
        ScreenFader.Set(1f);
        yield return new WaitForSeconds(0.5f);
        AudioManager.SetAmbience("room", "winter_wind", 0.18f, 4f);
        yield return ScreenFader.Fade(1f, 0f, 4f);
        yield return GetUp(2.6f, false, standPoint.position);
        Story.SetFlag("wokeAtDawn");
        Story.ChangeComposure(15f);
        PlayerControl.Unlock(this);
        yield return Thought(dawnThought);

        // The last letter (the typewriter's final ReplyLetterData) -- then the ending.
        yield return WaitForFlag("finalLetterSent");
        yield return WaitForQuiet(0.5f);
        yield return Thought(afterFinalLetterThought);
        yield return Ending();
    }

    void SetDreamOnly(bool on)
    {
        if (dreamOnly == null) return;
        foreach (var g in dreamOnly) if (g != null) g.SetActive(on);
    }

    IEnumerator OpenSafe()
    {
        PlayerControl.Lock(this);
        if (safeTrigger != null) AudioManager.PlayAt("safe_latch", safeTrigger.transform.position, 1f);
        yield return new WaitForSeconds(0.7f);
        AudioManager.PlayAt("metal_click", safeTrigger != null ? safeTrigger.transform.position : transform.position, 0.9f);
        if (safeContents != null) safeContents.SetActive(true);
        if (safeDoor != null)
        {
            // Hinge: the door's back edge. Swing outward around it.
            var r = safeDoor.GetComponentInChildren<Renderer>();
            Vector3 hinge = r.bounds.center - new Vector3(0f, 0f, r.bounds.extents.z);
            AudioManager.PlayAt("creak_1", hinge, 0.8f, 1f, 10f, 0.7f);
            float swung = 0f;
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                float target = safeDoorAngle * Mathf.SmoothStep(0f, 1f, t / 1.8f);
                safeDoor.RotateAround(hinge, Vector3.up, target - swung);
                swung = target;
                yield return null;
            }
        }
        // The safe's collider is one solid box around the whole safe, note and all. Once it is
        // open, it should still stop him walking through it but no longer stop his eye: on
        // Ignore Raycast the gaze passes it and finds the note inside.
        if (safeTrigger != null)
            foreach (var c in safeTrigger.GetComponentsInChildren<Collider>()) c.gameObject.layer = 2;
        Story.SetFlag("safeOpened");
        PlayerControl.Unlock(this);
        yield return Thought(safeOpenThought);
    }

    // The palace tears away and he is standing in Nikolai's room.
    IEnumerator IntoNikolaisRoom()
    {
        PlayerControl.Lock(this);
        HideHUD = true;
        AudioManager.PlayRandom("glitch", 4, 0.9f);
        AudioManager.Play("wake_stinger", 0.6f);
        yield return ScreenFader.FadeTo(1f, 0.35f, Color.white);
        AudioManager.StopAllAmbience(0.2f);
        yield return ScreenFader.FadeTo(1f, 0.25f);

        var p = PlayerControl.Player;
        var cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        p.transform.SetPositionAndRotation(nikolaiRoomSpawn.position, nikolaiRoomSpawn.rotation);
        cc.enabled = true;
        Story.SetFlag("inNikolaiRoom");
        Story.ChangeComposure(-25f);
        yield return new WaitForSeconds(1.5f);

        AudioManager.Play("tinnitus", 0.35f);
        AudioManager.SetAmbience("dread", "dream_drone", 0.25f, 4f);
        yield return ScreenFader.Fade(1f, 0f, 3.5f);
        HideHUD = false;
        PlayerControl.Unlock(this);
        DialogueManager.Play(Story.HasFlag("deniedTruth") ? derangedArrival : arrivalThought);
    }

    // The ending where the sickness wins: he scrubs his brother's blood from the boards,
    // calmly, and never once looks at him.
    IEnumerator Deranged()
    {
        while (true)
        {
            bool allClean = true;
            if (stains != null) foreach (var s in stains) if (s != null && !s.IsClean) allClean = false;
            if (allClean) break;
            yield return null;
        }
        Story.SetFlag("roomTidied");
        yield return WaitForQuiet(0.8f);
        PlayerControl.Lock(this);
        yield return Thought(derangedDone);
        HideHUD = true;
        Story.SetFlag("ch3_complete");
        Story.SetFlag("gameComplete");
        Story.SetFlag("endingDeranged");
        yield return ScreenFader.FadeTo(1f, 3f);
        AudioManager.StopAllAmbience(2f);
        yield return TextCard(endingDeranged, null, 10f);
        yield return TextCard("For Nikolai Fedorovich.\n\nAnd for everyone the state taught to live in one room.", null, 6f);
        yield return EndCard();
        PlayerPrefs.SetInt("DearAnna_Completed", 1);
        SceneLoader.LoadMainMenu();
    }

    IEnumerator Ending()
    {
        PlayerControl.Lock(this);
        HideHUD = true;
        Story.SetFlag("ch3_complete");
        Story.SetFlag("gameComplete");
        yield return ScreenFader.FadeTo(1f, 3f);
        AudioManager.StopAllAmbience(2f);
        yield return TextCard(Story.HasFlag("choseFight") ? endingFight : endingHome, null, 9f);
        yield return TextCard("For Nikolai Fedorovich.\n\nAnd for everyone the state taught to live in one room.", null, 6f);
        yield return EndCard();
        PlayerPrefs.SetInt("DearAnna_Completed", 1);
        SceneLoader.LoadMainMenu();
    }
}
