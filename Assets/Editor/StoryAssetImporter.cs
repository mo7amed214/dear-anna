using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Authoring tool: turns a story script (JSON, written outside Unity) into the story's
// ScriptableObject assets under Assets/Resources/Story. Writers work in one readable text
// file; the game only ever reads the generated assets. Re-running updates assets in place,
// so references from scenes stay intact.
//
// Dear Anna > Import Story Content   (reads <project>/Temp/story_import.json)
public static class StoryAssetImporter
{
    [Serializable] class JLine { public string speaker = "Stanislav"; public string text; public string sfx; public float holdSeconds; }
    [Serializable] class JDialogue { public string id; public bool blocking; public string flag; public string journalCategory; public string journalTitle; public JLine[] lines; }
    [Serializable] class JSeed { public string category; public string title; public string body; }
    [Serializable] class JLetter { public string id, title, body, scan, flagOnRead, itemId, thought; public bool handwritten = true; public float composure; public JSeed[] journal; }
    [Serializable] class JBlank { public string[] options; public string[] flags; }
    [Serializable] class JReply { public string id, title, prompt, flag, thought; public string[] required; public string[] segments; public JBlank[] blanks; public float composure; }
    [Serializable] class JBookLine { public string[] options; public string[] flags; }
    [Serializable] class JBook { public string id, title, flag, opening, closing; public string[] required; public JBookLine[] lines; public int spine; }
    [Serializable] class JItem { public string id, name, description, icon; }
    [Serializable] class JObjective { public int chapter; public string[] requires; public string[] until; public string text; }
    [Serializable] class JStory { public JDialogue[] dialogues; public JLetter[] letters; public JReply[] replies; public JBook[] books; public JItem[] items; public JObjective[] objectives; }

    const string Root = "Assets/Resources/Story";
    const string Parchment = "Assets/Textures/Letters/TranslationParchment.jpg";

    [MenuItem("Dear Anna/Import Story Content")]
    public static void Import()
    {
        string path = Path.Combine(Application.dataPath, "../Temp/story_import.json");
        if (!File.Exists(path)) { Debug.LogError("[StoryAssetImporter] No story file at " + path); return; }
        var story = JsonUtility.FromJson<JStory>(File.ReadAllText(path));

        foreach (var sub in new[] { "", "/Dialogues", "/Letters", "/Replies", "/Books", "/Items" }) Ensure(Root + sub);

        var dialogues = new Dictionary<string, DialogueData>();
        foreach (var d in story.dialogues)
        {
            var a = Get<DialogueData>(Root + "/Dialogues/" + d.id + ".asset");
            a.blocking = d.blocking;
            a.flagToSetWhenFinished = d.flag;
            a.journalCategory = d.journalCategory;
            a.journalTitle = d.journalTitle;
            a.lines = Array.ConvertAll(d.lines, l => new DialogueLine { speaker = l.speaker, text = l.text, sfx = l.sfx, holdSeconds = l.holdSeconds });
            EditorUtility.SetDirty(a);
            dialogues[d.id] = a;
        }
        DialogueData D(string id) => !string.IsNullOrEmpty(id) && dialogues.TryGetValue(id, out var x) ? x : null;

        var parchment = AssetDatabase.LoadAssetAtPath<Texture2D>(Parchment);
        foreach (var l in story.letters)
        {
            var a = Get<LetterData>(Root + "/Letters/" + l.id + ".asset");
            a.id = l.id; a.title = l.title; a.body = l.body; a.handwrittenFont = l.handwritten;
            a.handwrittenScan = string.IsNullOrEmpty(l.scan) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(l.scan);
            a.parchment = parchment;
            a.flagOnRead = l.flagOnRead; a.itemId = l.itemId; a.composureDelta = l.composure;
            a.thoughtAfterReading = D(l.thought);
            a.journal = l.journal == null ? new JournalSeed[0] : Array.ConvertAll(l.journal, j => new JournalSeed { category = j.category, title = j.title, body = j.body });
            EditorUtility.SetDirty(a);
        }

        foreach (var r in story.replies)
        {
            var a = Get<ReplyLetterData>(Root + "/Replies/" + r.id + ".asset");
            a.id = r.id; a.title = r.title; a.typewriterPrompt = r.prompt;
            a.segments = r.segments; a.requiredFlags = r.required; a.flagOnPosted = r.flag; a.composureDelta = r.composure;
            a.thoughtAfterPosting = D(r.thought);
            a.blanks = Array.ConvertAll(r.blanks, b => new ReplyBlank
            {
                options = b.options,
                optionFlags = b.flags != null && b.flags.Length == b.options.Length ? b.flags : new string[b.options.Length]
            });
            EditorUtility.SetDirty(a);
        }

        foreach (var b in story.books)
        {
            var a = Get<BookNoteData>(Root + "/Books/" + b.id + ".asset");
            a.id = b.id; a.title = b.title; a.requiredFlags = b.required; a.flagOnWritten = b.flag;
            a.opening = b.opening; a.closing = b.closing; a.spineColor = b.spine;
            a.lines = Array.ConvertAll(b.lines, x => new BookLine { options = x.options, optionFlags = x.flags != null && x.flags.Length == x.options.Length ? x.flags : null });
            EditorUtility.SetDirty(a);
        }

        foreach (var i in story.items)
        {
            var a = Get<ItemData>(Root + "/Items/" + i.id + ".asset");
            a.id = i.id; a.displayName = i.name; a.description = i.description;
            if (!string.IsNullOrEmpty(i.icon)) a.icon = AssetDatabase.LoadAssetAtPath<Texture2D>(i.icon);
            EditorUtility.SetDirty(a);
        }

        var obj = Get<ObjectiveData>(Root + "/Objectives.asset");
        obj.steps = Array.ConvertAll(story.objectives, o => new ObjectiveStep { chapter = o.chapter, requires = o.requires, until = o.until, text = o.text });
        EditorUtility.SetDirty(obj);

        AssetDatabase.SaveAssets();
        Debug.Log($"[StoryAssetImporter] {story.dialogues.Length} dialogues, {story.letters.Length} letters, {story.replies.Length} replies, {story.books.Length} books, {story.items.Length} items, {story.objectives.Length} objectives.");
    }

    static void Ensure(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        Ensure(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static T Get<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
        return a;
    }
}
