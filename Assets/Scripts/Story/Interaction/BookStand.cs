using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The book stand: every little book Stanislav has written stands here, spine out, in the
// order he wrote them. Because the books live in StoryStateManager, the shelf fills up
// across chapters -- the books written on the first night are still standing on it later.
//
// Look at a book and click to take it down: it opens as a two-page spread to read, the
// pages turning with the arrow keys or a click on either page.
public class BookStand : MonoBehaviour
{
    public Transform firstSlot;                 // where the first book stands; the rest follow along slotStep
    public Vector3 slotStep = new Vector3(0.045f, 0f, 0f);
    public Vector3 bookSize = new Vector3(0.032f, 0.2f, 0.145f);
    public GameObject[] bookModels;             // optional real book meshes (scaled to bookSize)
    public float interactDistance = 2.4f;

    // Muted, period cloth bindings -- dark enough to read as old books, still distinct.
    public static readonly Color[] Spines =
    {
        new Color(0.36f, 0.10f, 0.09f), new Color(0.13f, 0.20f, 0.16f), new Color(0.15f, 0.17f, 0.27f),
        new Color(0.33f, 0.25f, 0.14f), new Color(0.24f, 0.13f, 0.20f), new Color(0.18f, 0.18f, 0.17f)
    };

    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<string> spawnedIds = new List<string>();
    private int looking = -1;
    private int reading = -1;
    private int page;                           // index of the left page of the spread
    private List<string> pages;

    void Start() { Refresh(false); }

    public void Refresh(bool animateNewest)
    {
        var story = StoryStateManager.Instance;
        if (story == null || firstSlot == null) return;
        foreach (var go in spawned) if (go != null) Destroy(go);
        spawned.Clear(); spawnedIds.Clear();

        for (int i = 0; i < story.Books.Count; i++)
        {
            var b = story.Books[i];
            GameObject go;
            if (bookModels != null && bookModels.Length > 0 && bookModels[b.spineColor % bookModels.Length] != null)
            {
                go = Instantiate(bookModels[b.spineColor % bookModels.Length]);
                go.SetActive(true);   // the templates are kept hidden in the scene
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = bookSize;
                var r = go.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", Spines[b.spineColor % Spines.Length]);
                mat.SetFloat("_Smoothness", 0.25f);
                r.sharedMaterial = mat;
            }
            go.name = "WrittenBook_" + b.id;
            go.transform.SetParent(transform, true);
            go.transform.position = firstSlot.position + firstSlot.rotation * (slotStep * i);
            go.transform.rotation = firstSlot.rotation * Quaternion.Euler(0f, 0f, (i % 3 - 1) * 1.5f);
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
            spawned.Add(go); spawnedIds.Add(b.id);
        }
        if (animateNewest && spawned.Count > 0)
            AudioManager.PlayAt("book_place", spawned[spawned.Count - 1].transform.position, 0.9f);
    }

    void Update()
    {
        if (reading >= 0)
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { CloseBook(); return; }
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Turn(2);
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Turn(-2);
            return;
        }

        looking = -1;
        if (GameState.IsUIOpen) return;
        for (int i = 0; i < spawned.Count; i++)
            if (spawned[i] != null && Gaze.IsLookingAt(spawned[i].transform, interactDistance, 0.03f)) { looking = i; break; }
        if (looking >= 0 && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) OpenBook(looking);
    }

    void OpenBook(int i)
    {
        var story = StoryStateManager.Instance;
        reading = i; page = 0;
        pages = Paginate(story.Books[i].body);
        GameState.IsUIOpen = true;
        PlayerControl.Lock(this);
        PlayerControl.ShowCursor(true);
        AudioManager.Play("book_open", 0.8f);
    }

    void CloseBook()
    {
        reading = -1;
        GameState.IsUIOpen = false;
        PlayerControl.Unlock(this);
        PlayerControl.ShowCursor(false);
        AudioManager.Play("book_close", 0.8f);
    }

    void Turn(int delta)
    {
        int next = Mathf.Clamp(page + delta, 0, Mathf.Max(0, ((pages.Count - 1) / 2) * 2));
        if (next == page) return;
        page = next;
        AudioManager.PlayRandom("book_flip", 3, 0.8f);
    }

    // Splits a book into pages of roughly equal length at sentence boundaries. The first
    // page also carries the title, so it takes a little less text.
    static List<string> Paginate(string body)
    {
        var result = new List<string>();
        const int perPage = 520;
        string rest = body ?? "";
        while (rest.Length > 0)
        {
            int budget = result.Count == 0 ? perPage - 120 : perPage;
            if (rest.Length <= budget) { result.Add(rest.Trim()); break; }
            int cut = rest.LastIndexOfAny(new[] { '.', '?', '!' }, budget);
            if (cut < budget / 2) cut = rest.LastIndexOf(' ', budget);
            if (cut <= 0) cut = budget;
            result.Add(rest.Substring(0, cut + 1).Trim());
            rest = rest.Substring(cut + 1);
        }
        if (result.Count == 0) result.Add("");
        return result;
    }

    // Shared with BookWriter: an open book, two cream pages and a dark cloth edge.
    public static void DrawSpread(float u, out Rect left, out Rect right)
    {
        float w = Mathf.Min(1240 * u, Screen.width * 0.9f), h = Mathf.Min(760 * u, Screen.height * 0.84f);
        Rect book = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        UIStyle.Fill(new Rect(book.x - 14 * u, book.y - 12 * u, book.width + 28 * u, book.height + 24 * u), new Color(0.16f, 0.07f, 0.06f));
        Rect lp = new Rect(book.x, book.y, book.width / 2f, book.height);
        Rect rp = new Rect(book.center.x, book.y, book.width / 2f, book.height);
        UIStyle.PaperPanel(lp, true); UIStyle.PaperPanel(rp, true);
        // The gutter: a soft shadow where the pages meet the spine.
        for (int i = 0; i < 18; i++)
            UIStyle.Fill(new Rect(book.center.x - (18 - i) * u, book.y, u, book.height), new Color(0, 0, 0, 0.012f * i));
        for (int i = 0; i < 18; i++)
            UIStyle.Fill(new Rect(book.center.x + i * u, book.y, u, book.height), new Color(0, 0, 0, 0.012f * (18 - i)));
        float m = 56 * u;
        left = new Rect(lp.x + m, lp.y + m, lp.width - m * 1.5f, lp.height - m * 2f);
        right = new Rect(rp.x + m * 0.5f + 10 * u, rp.y + m, rp.width - m * 1.5f, rp.height - m * 2f);
    }

    void OnGUI()
    {
        var story = StoryStateManager.Instance;
        if (reading < 0)
        {
            if (looking >= 0 && !GameState.IsUIOpen && story != null && looking < story.Books.Count)
                GUI.Label(new Rect(Screen.width / 2 - 260, Screen.height - 45, 520, 30), "Click to read -- " + story.Books[looking].title, PaperUtil.PromptStyle());
            return;
        }

        GUI.depth = -10;
        float u = UIStyle.U;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.6f));
        DrawSpread(u, out Rect left, out Rect right);

        var body = UIStyle.Text(Mathf.RoundToInt(19 * u), UIStyle.Ink);
        var foot = UIStyle.Text(Mathf.RoundToInt(13 * u), UIStyle.InkFaded, TextAnchor.LowerCenter);
        float top = 0f;
        if (page == 0)
        {
            GUI.Label(new Rect(left.x, left.y, left.width, 44 * u), story.Books[reading].title, UIStyle.Text(Mathf.RoundToInt(28 * u), UIStyle.Ink, TextAnchor.UpperCenter, true));
            top = 60 * u;
        }
        if (page < pages.Count) GUI.Label(new Rect(left.x, left.y + top, left.width, left.height - top), pages[page], body);
        if (page + 1 < pages.Count) GUI.Label(right, pages[page + 1], body);
        GUI.Label(new Rect(left.x, left.yMax, left.width, 30 * u), (page + 1).ToString(), foot);
        if (page + 1 < pages.Count) GUI.Label(new Rect(right.x, right.yMax, right.width, 30 * u), (page + 2).ToString(), foot);

        // Click either page to turn back or forward.
        if (GUI.Button(new Rect(left.x - 40 * u, left.y - 40 * u, left.width + 60 * u, left.height + 80 * u), GUIContent.none, GUIStyle.none)) Turn(-2);
        if (GUI.Button(new Rect(right.x - 20 * u, right.y - 40 * u, right.width + 60 * u, right.height + 80 * u), GUIContent.none, GUIStyle.none)) Turn(2);

        var hint = UIStyle.Text(Mathf.RoundToInt(14 * u), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, 0.6f), TextAnchor.MiddleCenter);
        GUI.Label(new Rect(0, Screen.height - 44 * u, Screen.width, 24 * u), pages.Count > 2 ? "Click a page or use the arrow keys to turn      Esc to put it back" : "Esc to put it back", hint);
    }
}
