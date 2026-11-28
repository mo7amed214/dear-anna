using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Base class for the three chapter scenes. A director owns its chapter's running order:
// the title card, the opening, and the beats that wait on story flags -- every chapter
// subclass is a single readable coroutine (Run) built from the helpers below.
//
// Shared by all chapters:
//   * BeginChapter on StoryStateManager (snapshot, defaults if started cold)
//   * the title card: "DEAR ANNA", the chapter number and name, an optional epigraph
//   * WaitForFlag / Thought helpers, and the waking camera moves
public abstract class ChapterDirector : MonoBehaviour
{
    public static ChapterDirector Current { get; private set; }

    [Header("Chapter")]
    public int chapter = 1;
    public string chapterTitle = "My Darling";
    [TextArea(2, 5)] public string epigraph;
    public string epigraphSource;
    public AudioClip titleMusic;

    [Header("Waking")]
    public float lyingTilt = -38f;        // how far up the gaze is while lying in bed (negative = up)

    public bool HideHUD { get; protected set; } = true;

    // ---- title card state, drawn in OnGUI
    private enum CardPart { None, Title, Epigraph, Text, End }
    private CardPart card;
    private float cardAlpha;
    private string cardText;
    private Texture2D cardImage;
    private AudioSource music;

    protected virtual void Awake()
    {
        Current = this;
        PlayerControl.ClearAll();
        GameState.IsUIOpen = false;
        GameState.IsDreaming = false;
        ScreenFader.Set(1f);
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
    }

    protected virtual void Start()
    {
        StoryStateManager.Instance.BeginChapter(chapter);
        ObjectiveManager.Instance?.Refresh(false);
        StartCoroutine(Run());
    }

    void OnDestroy() { if (Current == this) Current = null; }

    protected abstract IEnumerator Run();

    // The bed asks these (SleepInteract): may he sleep right now, and what happens if he does.
    public virtual bool CanSleep => false;
    public virtual void Sleep() { }

    // ------------------------------------------------------------------ helpers
    protected static StoryStateManager Story => StoryStateManager.Instance;

    protected IEnumerator WaitForFlag(string flag)
    {
        while (!StoryStateManager.Has(flag)) yield return null;
    }

    protected IEnumerator WaitForAny(params string[] flags)
    {
        while (!Story.HasAny(flags)) yield return null;
    }

    protected IEnumerator Thought(DialogueData d) { yield return DialogueManager.PlayAndWait(d); }

    // Waits until no paper UI is open and no thought is playing -- so the next beat never
    // lands on top of a letter the player is still reading.
    protected IEnumerator WaitForQuiet(float extra = 0.6f)
    {
        while (GameState.IsUIOpen || (DialogueManager.Instance != null && DialogueManager.Instance.IsPlaying)) yield return null;
        yield return new WaitForSeconds(extra);
    }

    // DEAR ANNA / CHAPTER ONE / My Darling, then the epigraph if this chapter has one.
    protected IEnumerator TitleCard()
    {
        HideHUD = true;
        PlayerControl.Lock(this);
        ScreenFader.Set(1f);
        if (titleMusic != null) { music.clip = titleMusic; music.volume = 0f; music.Play(); StartCoroutine(FadeMusic(0.45f, 3f)); }

        yield return ShowCard(CardPart.Title, null, null, 5.0f);
        if (!string.IsNullOrEmpty(epigraph)) yield return ShowCard(CardPart.Epigraph, epigraph, null, 7.5f);
        PlayerControl.Unlock(this);
    }

    // The last card: the title alone, then the credits beneath it.
    protected IEnumerator EndCard()
    {
        PlayerControl.Lock(this);
        if (titleMusic != null) { music.clip = titleMusic; music.volume = 0f; music.Play(); StartCoroutine(FadeMusic(0.5f, 3f)); }
        yield return ShowCard(CardPart.End, null, null, 12f);
        StopTitleMusic(2f);
        PlayerControl.Unlock(this);
    }

    // A page of text over black (the prologue), optionally over a faded photograph.
    protected IEnumerator TextCard(string text, Texture2D image = null, float seconds = 6f)
    {
        PlayerControl.Lock(this);
        yield return ShowCard(CardPart.Text, text, image, seconds);
        PlayerControl.Unlock(this);
    }

    IEnumerator ShowCard(CardPart part, string text, Texture2D image, float seconds)
    {
        card = part; cardText = text; cardImage = image;
        for (float t = 0; t < 1.4f; t += Time.deltaTime) { cardAlpha = t / 1.4f; yield return null; }
        cardAlpha = 1f;
        // Hold -- any key moves on early once the card has been up for a moment.
        float held = 0f;
        while (held < seconds && !(held > 1.2f && AnyKey())) { held += Time.deltaTime; yield return null; }
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { cardAlpha = 1f - t / 1.2f; yield return null; }
        cardAlpha = 0f; card = CardPart.None;
        yield return new WaitForSeconds(0.3f);
    }

    protected IEnumerator FadeMusic(float to, float seconds)
    {
        float from = music.volume;
        for (float t = 0; t < seconds; t += Time.deltaTime) { music.volume = Mathf.Lerp(from, to, t / seconds); yield return null; }
        music.volume = to;
        if (to <= 0f) music.Stop();
    }

    protected void StopTitleMusic(float seconds = 4f) { if (music.isPlaying) StartCoroutine(FadeMusic(0f, seconds)); }

    static bool AnyKey() => (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

    // ------------------------------------------------------------------ the waking camera
    protected CinemachineCamera FirstPersonCam => CameraRig.Instance != null ? CameraRig.Instance.firstPersonCamera : null;

    // Lying in bed, eyes on the ceiling: the camera is lowered to pillow height and tilted
    // straight up. Used for every awakening in the game.
    protected void LieInBed(Transform bedHead, float yaw)
    {
        var p = PlayerControl.Player;
        if (p == null) return;
        GameState.IsUIOpen = true;    // lying in bed is a cinematic moment: no prompts
        var cc = p.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        // The controller stays off while he lies in the bed's own collider; GetUp re-enables it.
        p.transform.SetPositionAndRotation(new Vector3(bedHead.position.x, p.transform.position.y, bedHead.position.z), Quaternion.Euler(0f, yaw, 0f));
        var cam = FirstPersonCam;
        if (cam == null) return;
        cam.transform.localPosition = new Vector3(0f, -0.72f, 0f);
        var pt = cam.GetComponent<CinemachinePanTilt>();
        if (pt != null) pt.TiltAxis.Value = lyingTilt;
    }

    // Sitting up and getting out of bed: the eye rises to standing height and the gaze
    // comes down off the ceiling. violent = the jolt of waking from a nightmare.
    protected IEnumerator GetUp(float seconds, bool violent, Vector3 standAt)
    {
        var cam = FirstPersonCam;
        var p = PlayerControl.Player;
        if (cam == null || p == null) yield break;
        var pt = cam.GetComponent<CinemachinePanTilt>();
        Vector3 fromPos = cam.transform.localPosition, toPos = new Vector3(0f, 0.63f, 0f);
        float fromTilt = pt != null ? pt.TiltAxis.Value : 0f;
        var cc = p.GetComponent<CharacterController>();
        Vector3 fromWorld = p.transform.position;
        if (!violent) AudioManager.Play("creak_" + Random.Range(0, 3), 0.8f);

        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float k = violent ? 1f - Mathf.Pow(1f - t / seconds, 3f) : Mathf.SmoothStep(0f, 1f, t / seconds);
            Vector3 shake = violent ? Random.insideUnitSphere * 0.02f * (1f - t / seconds) : Vector3.zero;
            cam.transform.localPosition = Vector3.Lerp(fromPos, toPos, k) + shake;
            if (pt != null) pt.TiltAxis.Value = Mathf.Lerp(fromTilt, violent ? 8f : 4f, k);
            if (cc != null) cc.enabled = false;
            p.transform.position = Vector3.Lerp(fromWorld, new Vector3(standAt.x, fromWorld.y, standAt.z), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t / seconds - 0.3f) / 0.7f)));
            yield return null;
        }
        cam.transform.localPosition = toPos;
        if (cc != null) cc.enabled = true;
        GameState.IsUIOpen = false;
    }

    // The nightmare's end: black, a white flash, a gasp, the heart racing.
    protected IEnumerator WakeWithAJolt(Transform bedHead, float yaw, Vector3 standAt)
    {
        PlayerControl.Lock(this);
        LieInBed(bedHead, yaw);
        ScreenFader.Set(1f);
        yield return new WaitForSeconds(0.5f);
        AudioManager.Play("wake_gasp", 1f);
        AudioManager.SetAmbience("heart", "heartbeat_fast", 0.6f, 0.1f);
        ScreenFader.Set(0.85f, Color.white);
        ScreenFader.Fade(0.85f, 0f, 1.1f, Color.white);
        yield return GetUp(0.55f, true, (bedHead.position + standAt) * 0.5f);
        yield return new WaitForSeconds(1.2f);
        AudioManager.SetAmbience("heart", "heartbeat_slow", 0.35f, 4f);
        PlayerControl.Unlock(this);
    }

    // ------------------------------------------------------------------ drawing
    protected virtual void OnGUI()
    {
        if (card == CardPart.None || cardAlpha <= 0f) return;
        GUI.depth = -1080;
        float u = UIStyle.U;
        float a = cardAlpha;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);

        Color bone = UIStyle.Bone;
        if (card == CardPart.Title)
        {
            float cy = Screen.height * 0.42f;
            GUI.Label(new Rect(0, cy - 120 * u, Screen.width, 120 * u), "Dear Anna",
                UIStyle.Text(Mathf.RoundToInt(96 * u), new Color(bone.r, bone.g, bone.b, a), TextAnchor.MiddleCenter, true));
            UIStyle.Fill(new Rect(Screen.width / 2f - 70 * u, cy + 14 * u, 140 * u, 1), new Color(bone.r, bone.g, bone.b, 0.35f * a));
            GUI.Label(new Rect(0, cy + 34 * u, Screen.width, 30 * u), "CHAPTER " + NumberWord(chapter),
                UIStyle.Text(Mathf.RoundToInt(17 * u), new Color(bone.r, bone.g, bone.b, 0.7f * a), TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0, cy + 70 * u, Screen.width, 60 * u), chapterTitle,
                UIStyle.Text(Mathf.RoundToInt(40 * u), new Color(bone.r, bone.g, bone.b, a), TextAnchor.MiddleCenter, true));
        }
        else if (card == CardPart.End)
        {
            float cy = Screen.height * 0.36f;
            GUI.Label(new Rect(0, cy - 110 * u, Screen.width, 120 * u), "Dear Anna",
                UIStyle.Text(Mathf.RoundToInt(96 * u), new Color(bone.r, bone.g, bone.b, a), TextAnchor.MiddleCenter, true));
            UIStyle.Fill(new Rect(Screen.width / 2f - 70 * u, cy + 24 * u, 140 * u, 1), new Color(bone.r, bone.g, bone.b, 0.35f * a));
            string credits = "A game by Mohamed Ashraf\nDMET 909 Video Game Design  -  German University in Cairo\n\n" +
                             "Music  -  Frederic Chopin\nSound  -  Kenney (CC0) and original\nPhotographs  -  public domain, via Wikimedia Commons";
            GUI.Label(new Rect(0, cy + 56 * u, Screen.width, 220 * u), credits,
                UIStyle.Text(Mathf.RoundToInt(17 * u), new Color(bone.r, bone.g, bone.b, 0.65f * a), TextAnchor.UpperCenter));
        }
        else if (card == CardPart.Epigraph)
        {
            float w = Mathf.Min(980 * u, Screen.width * 0.75f);
            var st = UIStyle.Text(Mathf.RoundToInt(28 * u), new Color(bone.r, bone.g, bone.b, a), TextAnchor.MiddleCenter, false, FontStyle.Italic);
            float h = st.CalcHeight(new GUIContent("“" + cardText + "”"), w);
            float y = Screen.height * 0.45f - h / 2f;
            GUI.Label(new Rect((Screen.width - w) / 2f, y, w, h), "“" + cardText + "”", st);
            GUI.Label(new Rect((Screen.width - w) / 2f, y + h + 28 * u, w, 30 * u), epigraphSource,
                UIStyle.Text(Mathf.RoundToInt(17 * u), new Color(bone.r, bone.g, bone.b, 0.6f * a), TextAnchor.MiddleCenter));
        }
        else if (card == CardPart.Text)
        {
            if (cardImage != null)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.7f, 0.7f, 0.7f, 0.5f * a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), cardImage, ScaleMode.ScaleAndCrop);
                GUI.color = new Color(0, 0, 0, a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), UIStyle.Vignette);
                GUI.color = prev;
            }
            float w = Mathf.Min(900 * u, Screen.width * 0.72f);
            var st = UIStyle.Text(Mathf.RoundToInt(26 * u), new Color(bone.r, bone.g, bone.b, a), TextAnchor.MiddleCenter);
            float h = st.CalcHeight(new GUIContent(cardText), w);
            UIStyle.ShadowLabel(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), cardText, st, 1f);
        }
    }

    static string NumberWord(int n) => n switch { 1 => "ONE", 2 => "TWO", 3 => "THREE", 4 => "FOUR", _ => n.ToString() };
}
