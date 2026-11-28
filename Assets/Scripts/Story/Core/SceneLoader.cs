using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Moves the player between chapters. A chapter change is never just "load the next
// scene": it is gated on the story flag that closes the chapter (ch1_complete...), and
// it shows a loading page with a recap written from what the player actually did --
// the choices they made, the letters they sent -- before the next chapter's title card.
// Scenes load with LoadSceneAsync behind the page; StoryStateManager, being
// DontDestroyOnLoad, carries the story across.
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    public static readonly string[] Scenes =
    {
        "MainMenu", "Chapter1_MyDarling", "Chapter2_TheDreamPalace", "Chapter3_Nikolai"
    };

    public static readonly string[] ChapterTitles = { "", "My Darling", "The Dream Palace", "Nikolai" };

    public static bool IsLoading { get; private set; }

    private string pageTitle, pageBody, pageFooter;
    private float pageAlpha, progress;
    private bool waitingForKey;

    void Awake() { Instance = this; }

    // Opens the next chapter only if the flag closing the current one is set.
    public static bool TryLoadChapter(int chapter, string recap)
    {
        if (chapter > 1 && !StoryStateManager.Has("ch" + (chapter - 1) + "_complete"))
        {
            Debug.LogWarning("[SceneLoader] Chapter " + chapter + " is locked: ch" + (chapter - 1) + "_complete not set.");
            return false;
        }
        Instance.StartCoroutine(Instance.LoadRoutine(Scenes[chapter], "Chapter " + Roman(chapter) + "  -  " + ChapterTitles[chapter], recap, true));
        return true;
    }

    public static void LoadMainMenu()
    {
        Instance.StartCoroutine(Instance.LoadRoutine(Scenes[0], null, null, false));
    }

    // Used by the menu and by "restart chapter": no recap, just a short dark page.
    public static void LoadChapterDirect(int chapter)
    {
        Instance.StartCoroutine(Instance.LoadRoutine(Scenes[chapter], "Chapter " + Roman(chapter) + "  -  " + ChapterTitles[chapter], null, false));
    }

    public static string Roman(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => n.ToString() };

    IEnumerator LoadRoutine(string scene, string title, string recap, bool waitForKey)
    {
        if (IsLoading) yield break;
        IsLoading = true;
        Time.timeScale = 1f;
        AudioManager.StopAllAmbience(1.2f);
        DialogueManager.Clear();
        yield return ScreenFader.FadeTo(1f, 1.2f);

        pageTitle = title; pageBody = recap; pageFooter = "";
        progress = 0f;
        GameState.IsUIOpen = false;
        GameState.IsDreaming = false;
        PlayerControl.ClearAll();

        // The page fades up over black while the scene loads underneath it.
        float t = 0f;
        var op = SceneManager.LoadSceneAsync(scene);
        op.allowSceneActivation = false;
        while (op.progress < 0.9f || t < (string.IsNullOrEmpty(recap) ? 1.2f : 4f))
        {
            t += Time.unscaledDeltaTime;
            pageAlpha = Mathf.Clamp01(t / 1f);
            progress = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }
        progress = 1f;

        if (waitForKey && !string.IsNullOrEmpty(recap))
        {
            waitingForKey = true;
            pageFooter = "Press any key";
            while (!AnyKey()) yield return null;
            waitingForKey = false;
            AudioManager.Play("paper_rustle", 0.5f);
        }

        for (float f = 1f; f > 0f; f -= Time.unscaledDeltaTime * 1.5f) { pageAlpha = f; yield return null; }
        pageAlpha = 0f;
        ScreenFader.Set(1f);
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        IsLoading = false;
        // The new scene's ChapterDirector (or the menu) fades the picture in itself.
    }

    static bool AnyKey()
    {
        return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
    }

    void OnGUI()
    {
        if (!IsLoading || pageAlpha <= 0f) return;
        GUI.depth = -1100;
        float u = UIStyle.U;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(UIStyle.Night.r, UIStyle.Night.g, UIStyle.Night.b, 1f));
        Color prev = GUI.color;
        GUI.color = new Color(1, 1, 1, pageAlpha);

        float w = Mathf.Min(900 * u, Screen.width * 0.8f);
        float x = (Screen.width - w) / 2f;
        float y = Screen.height * 0.26f;
        if (!string.IsNullOrEmpty(pageTitle))
        {
            GUI.Label(new Rect(x, y, w, 60 * u), pageTitle, UIStyle.Text(Mathf.RoundToInt(40 * u), UIStyle.Bone, TextAnchor.MiddleCenter, true));
            y += 80 * u;
            UIStyle.Fill(new Rect(Screen.width / 2f - 60 * u, y, 120 * u, 1), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, 0.4f * pageAlpha));
            y += 40 * u;
        }
        if (!string.IsNullOrEmpty(pageBody))
        {
            var st = UIStyle.Text(Mathf.RoundToInt(21 * u), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, 0.85f), TextAnchor.UpperCenter, false, FontStyle.Italic);
            GUI.Label(new Rect(x, y, w, Screen.height * 0.4f), pageBody, st);
        }

        // A single hairline that fills as the chapter loads.
        float bw = 240 * u;
        Rect bar = new Rect((Screen.width - bw) / 2f, Screen.height - 110 * u, bw, 1);
        UIStyle.Fill(bar, new Color(1, 1, 1, 0.12f * pageAlpha));
        UIStyle.Fill(new Rect(bar.x, bar.y, bw * progress, 1), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, 0.6f * pageAlpha));
        if (waitingForKey)
        {
            float blink = 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 2.2f);
            GUI.Label(new Rect(0, Screen.height - 90 * u, Screen.width, 30 * u), pageFooter,
                UIStyle.Text(Mathf.RoundToInt(15 * u), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, blink), TextAnchor.MiddleCenter));
        }
        GUI.color = prev;
    }
}
