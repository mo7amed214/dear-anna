using UnityEngine;
using UnityEngine.InputSystem;

// The bed. Look at it and press E to sleep -- but only when the story says he can.
//
// What sleeping *does* belongs to the chapter, not the bed: in chapter one it plays the
// first nightmare, later it ends the chapter and carries Stanislav into the next dream.
// So the bed simply asks the current ChapterDirector whether sleep is allowed right now
// (CanSleep) and hands the moment over to it (Sleep). Before that, the bed offers nothing.
public class SleepInteract : MonoBehaviour
{
    public float interactDistance = 2.5f;

    private bool lookingAtBed;

    void Update()
    {
        var director = ChapterDirector.Current;
        lookingAtBed = false;
        if (director == null || !director.CanSleep || GameState.IsUIOpen || GameState.IsDreaming) return;

        lookingAtBed = Gaze.IsLookingAt(this, interactDistance);
        if (lookingAtBed && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            lookingAtBed = false;
            AudioManager.Play("creak_" + Random.Range(0, 3), 0.7f);
            director.Sleep();
        }
    }

    void OnGUI()
    {
        if (lookingAtBed && !GameState.IsUIOpen && !GameState.IsDreaming)
        {
            GUI.Label(new Rect(Screen.width / 2 - 100, Screen.height - 45, 200, 30), "Press E to sleep", PaperUtil.PromptStyle());
        }
    }
}
