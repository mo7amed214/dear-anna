using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// The general-purpose story trigger. One component covers the three ways a beat starts:
//   ZoneEnter -- the player walks into an area (a box, read from this object's collider bounds)
//   Interact  -- the player looks at this object and presses E
//   OnStart   -- as soon as its conditions are met (used for beats that follow other beats)
// When it fires it can play a thought (DialogueData), set flags, keep an item, write a
// journal entry, play a sound, shift composure and call any UnityEvent -- and, unless told
// otherwise, it fires only once, so a beat never replays.
public class NarrativeTrigger : MonoBehaviour
{
    public enum Mode { ZoneEnter, Interact, OnStart }

    public Mode mode = Mode.Interact;
    public string prompt = "Press E to look closer";
    public float interactDistance = 2.5f;
    public float gazeRadius = 0.15f;

    [Header("Conditions")]
    public string[] requiredFlags;
    public string[] blockedByFlags;
    public bool fireOnce = true;

    [Header("Effects")]
    public DialogueData thought;
    public string[] flagsToSet;
    public string itemToKeep;
    public string journalCategory = "Memories";
    public string journalTitle;
    [TextArea(2, 6)] public string journalBody;
    public string sfx;
    public bool sfxAtThisPosition = true;
    public float composureDelta;
    public UnityEvent onTriggered;

    private bool fired, lookingAt;
    private Collider zone;

    void Awake() { zone = GetComponent<Collider>(); }

    bool ConditionsMet()
    {
        var s = StoryStateManager.Instance;
        return s != null && s.HasAll(requiredFlags) && !s.HasAny(blockedByFlags);
    }

    void Update()
    {
        lookingAt = false;
        if ((fired && fireOnce) || !ConditionsMet() || PauseMenu.IsPaused) return;

        switch (mode)
        {
            case Mode.OnStart:
                Fire();
                break;
            case Mode.ZoneEnter:
                var p = PlayerControl.Player;
                if (p != null && zone != null && zone.bounds.Contains(p.transform.position + Vector3.up * 0.2f)) Fire();
                break;
            case Mode.Interact:
                if (GameState.IsUIOpen) return;
                lookingAt = Gaze.IsLookingAt(this, interactDistance, gazeRadius);
                if (lookingAt && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Fire();
                break;
        }
    }

    public void Fire()
    {
        fired = true;
        var s = StoryStateManager.Instance;
        if (!string.IsNullOrEmpty(sfx))
        {
            if (sfxAtThisPosition) AudioManager.PlayAt(sfx, transform.position, 1f);
            else AudioManager.Play(sfx);
        }
        if (thought != null) DialogueManager.Play(thought);
        if (s != null)
        {
            if (flagsToSet != null) foreach (var f in flagsToSet) s.SetFlag(f);
            s.AddItem(itemToKeep);
            if (!string.IsNullOrEmpty(journalTitle)) s.AddJournal(journalCategory, journalTitle, journalBody);
            if (composureDelta != 0f) s.ChangeComposure(composureDelta);
        }
        onTriggered?.Invoke();
    }

    void OnGUI()
    {
        if (!lookingAt || GameState.IsUIOpen || string.IsNullOrEmpty(prompt)) return;
        GUI.Label(new Rect(Screen.width / 2 - 260, Screen.height - 45, 520, 30), prompt, PaperUtil.PromptStyle());
    }
}
