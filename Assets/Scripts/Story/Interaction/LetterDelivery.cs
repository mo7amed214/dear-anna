using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Delivers one LetterData under the door once the story is ready for it.
//
// The envelope (the same EnvelopeRoot prop as the first letter) appears only when every
// required flag is set, either already lying on the floor (it came in the night) or
// sliding in from under the door. Picking it up opens the shared letter reader; folding
// it away (Esc) archives it, keeps it in the inventory, records a journal entry, sets the
// letter's flag and lets Stanislav react to it.
public class LetterDelivery : MonoBehaviour
{
    public LetterData letter;
    public string[] requiredFlags;
    public string[] blockedByFlags;          // e.g. the "keep fighting" version of a letter is blocked by "choseHome"
    public GameObject envelopePrefab;
    public bool alreadyOnFloor;               // true: no slide, it has been there since the night
    public float delay = 1.5f;
    public string knockSfx;                   // e.g. "door_knock" before the slide
    public Vector3 slideFrom = new Vector3(0f, 0.05f, -3.05f);
    public Vector3 slideTo = new Vector3(0f, 0.05f, -2.5f);
    public Vector3 envelopeEuler = new Vector3(4f, 20f, 3f);

    private bool delivered, reading, done;
    private EnvelopeLetter envelope;
    private readonly LetterReaderUI.ReaderState reader = new LetterReaderUI.ReaderState();
    private AudioSource voice;
    private int voicePart = -1;

    public bool IsReading => reading;

    void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
    }

    void Update()
    {
        var story = StoryStateManager.Instance;
        if (letter == null || story == null) return;

        if (!delivered && !done)
        {
            if (!string.IsNullOrEmpty(letter.flagOnRead) && story.HasFlag(letter.flagOnRead)) { done = true; return; }
            if (story.HasAll(requiredFlags) && !story.HasAny(blockedByFlags)) { delivered = true; StartCoroutine(Deliver()); }
            return;
        }

        if (reading)
        {
            UpdateVoice();
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) Close();
        }
    }

    IEnumerator Deliver()
    {
        yield return new WaitForSeconds(alreadyOnFloor ? 0f : delay);
        if (envelopePrefab == null) yield break;

        var go = Instantiate(envelopePrefab);
        go.name = "Envelope_" + letter.id;
        go.transform.rotation = Quaternion.Euler(envelopeEuler);
        envelope = go.GetComponent<EnvelopeLetter>() ?? go.AddComponent<EnvelopeLetter>();
        envelope.OnPickedUp += Open;

        if (alreadyOnFloor)
        {
            go.transform.position = slideTo;
        }
        else
        {
            if (!string.IsNullOrEmpty(knockSfx))
            {
                AudioManager.PlayAt(knockSfx, slideFrom + Vector3.up * 1.2f, 1f, 2f, 14f);
                yield return new WaitForSeconds(2.2f);
            }
            AudioManager.PlayAt("paper_slide", slideFrom, 0.9f, 1.5f, 10f);
            envelope.BeginDelivery(slideFrom, slideTo);
        }
    }

    void Open()
    {
        reading = true;
        GameState.IsUIOpen = true;
        LetterReaderUI.ResetReveal(reader);
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("paper_rustle", 0.8f);
        if (StoryStateManager.Instance != null) StoryStateManager.Instance.AddItem(letter.itemId);
        voicePart = -1;
        if (letter.voiceParts != null && letter.voiceParts.Length > 0) NextVoicePart();
    }

    void UpdateVoice()
    {
        if (voicePart >= 0 && !voice.isPlaying) NextVoicePart();
    }

    void NextVoicePart()
    {
        voicePart++;
        if (letter.voiceParts == null || voicePart >= letter.voiceParts.Length) { voicePart = -1; return; }
        voice.clip = letter.voiceParts[voicePart];
        if (voice.clip != null) voice.Play();
    }

    void Close()
    {
        reading = false;
        done = true;
        voice.Stop();
        voicePart = -1;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
        AudioManager.Play("paper_rustle", 0.6f);

        // Archived once, even if the same letter could somehow be opened again.
        bool archived = false;
        foreach (var e in GameState.Archive) if (e.title == letter.title && e.body == letter.body) archived = true;
        if (!archived) GameState.Archive.Add(new GameState.LetterEntry { title = letter.title, body = letter.body, incoming = true });

        var story = StoryStateManager.Instance;
        if (story != null)
        {
            story.ChangeComposure(letter.composureDelta);
            JournalSeed.AddAll(letter.journal);
            story.SetFlag(letter.flagOnRead);
        }
        if (letter.thoughtAfterReading != null) DialogueManager.Play(letter.thoughtAfterReading);
    }

    void OnGUI()
    {
        if (!reading) return;
        GUI.depth = -10;
        PaperUtil.EnsureNoScrollbarHover();
        LetterReaderUI.Draw(reader, letter.title, letter.body, letter.handwrittenScan, letter.parchment, letter.handwrittenFont);
    }
}
