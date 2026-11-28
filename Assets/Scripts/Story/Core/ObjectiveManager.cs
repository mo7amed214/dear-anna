using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps the objective in step with the story. It never stores "the current objective"
// as its own state: whenever a story flag is set (StoryStateManager.OnFlagSet) or a
// chapter loads, it re-reads ObjectiveData and picks the step whose requirements are met
// and whose "until" flags are not -- so the tracker always reflects the real story state,
// whatever order the player did things in.
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    public string Current { get; private set; } = "";
    public float ChangedAt { get; private set; } = -100f;
    public event Action<string> OnObjectiveChanged;

    private ObjectiveData data;
    private bool subscribed;

    void Awake()
    {
        Instance = this;
        data = Resources.Load<ObjectiveData>("Story/Objectives");
        SceneManager.sceneLoaded += (s, m) => Refresh(false);
    }

    void Update()
    {
        // StoryStateManager is created in the same frame; subscribe once it exists.
        if (!subscribed && StoryStateManager.Instance != null)
        {
            StoryStateManager.Instance.OnFlagSet += _ => Refresh(true);
            subscribed = true;
            Refresh(false);
        }
    }

    public void Refresh(bool announce)
    {
        var story = StoryStateManager.Instance;
        if (data == null || story == null) return;

        string next = "";
        foreach (var step in data.steps)
        {
            if (step.chapter != story.CurrentChapter) continue;
            if (!story.HasAll(step.requires)) continue;
            if (story.HasAny(step.until)) continue;
            next = step.text;   // later steps in the list win
        }

        if (next == Current) return;
        Current = next;
        ChangedAt = Time.unscaledTime;
        if (announce && !string.IsNullOrEmpty(next)) AudioManager.Play("objective_chime", 0.35f);
        OnObjectiveChanged?.Invoke(next);
    }
}
