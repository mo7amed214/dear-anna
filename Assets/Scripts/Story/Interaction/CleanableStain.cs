using System;
using UnityEngine;
using UnityEngine.InputSystem;

// A bloodstain Stanislav can scrub away -- the ending where he has given in to the sickness.
// He does not see his brother's body; he sees an untidy room, and tidies it. The player
// sees everything. Hold E while looking at a stain: each scrub shrinks it and wears it
// paler, and the last one lifts it from the boards. Only active while its flags are set.
public class CleanableStain : MonoBehaviour
{
    public string[] requiredFlags;
    public string prompt = "Hold E to scrub the floor";
    public int scrubsNeeded = 3;
    public float scrubSeconds = 1.1f;
    public float interactDistance = 2.6f;
    public DialogueData thoughtWhenClean;      // what he says when this one is gone

    public static event Action<CleanableStain> OnCleaned;
    public bool IsClean { get; private set; }

    private int scrubs;
    private float held;
    private bool looking;
    private Vector3 baseScale;
    private Renderer rend;
    private MaterialPropertyBlock block;

    void Awake()
    {
        baseScale = transform.localScale;
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        // A trigger-only collider so the eye can land on a flat decal.
        if (GetComponent<Collider>() == null)
        {
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(1f, 1f, 0.05f);
        }
    }

    void Update()
    {
        looking = false;
        if (IsClean || GameState.IsUIOpen || PauseMenu.IsPaused) return;
        var s = StoryStateManager.Instance;
        if (s == null || !s.HasAll(requiredFlags)) return;

        looking = Gaze.IsLookingAt(this, interactDistance, 0.1f);
        var k = Keyboard.current;
        bool holding = looking && k != null && k.eKey.isPressed;
        if (holding)
        {
            if (held == 0f) AudioManager.Play("paper_rustle", 0.35f, 0.7f);
            held += Time.deltaTime;
            if (Mathf.Repeat(held, 0.3f) < Time.deltaTime) AudioManager.Play("pen_scratch", 0.45f, 0.55f);   // a brush on boards
            if (held >= scrubSeconds) Scrub();
        }
        else held = 0f;
    }

    void Scrub()
    {
        held = 0f;
        scrubs++;
        float left = 1f - scrubs / (float)scrubsNeeded;
        AudioManager.Play("paper_rustle", 0.7f, 0.6f);   // the cloth wrung against the boards
        if (left <= 0.001f)
        {
            IsClean = true;
            rend.enabled = false;
            StoryStateManager.Instance?.ChangeComposure(4f);   // tidying calms him. That is the horror.
            if (thoughtWhenClean != null) DialogueManager.Play(thoughtWhenClean);
            OnCleaned?.Invoke(this);
            return;
        }
        // Smaller, and smeared paler, each time.
        transform.localScale = new Vector3(baseScale.x * (0.45f + 0.55f * left), baseScale.y * (0.45f + 0.55f * left), baseScale.z);
        rend.GetPropertyBlock(block);
        block.SetColor("_BaseColor", Color.Lerp(new Color(0.75f, 0.55f, 0.55f), Color.white, left));
        rend.SetPropertyBlock(block);
    }

    void OnGUI()
    {
        if (!looking || IsClean) return;
        GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height - 45, 400, 30), prompt, PaperUtil.PromptStyle());
        if (held > 0f)
        {
            float w = 160f;
            UIStyle.Fill(new Rect(Screen.width / 2f - w / 2f, Screen.height - 14, w, 2), new Color(1, 1, 1, 0.15f));
            UIStyle.Fill(new Rect(Screen.width / 2f - w / 2f, Screen.height - 14, w * Mathf.Clamp01(held / scrubSeconds), 2), UIStyle.Accent);
        }
    }
}
