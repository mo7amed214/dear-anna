using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Builds the game's scenes from the hand-built room + dream palace (SampleScene), so the
// three chapters always share one set of geometry and differ only in their story wiring.
//
//   Dear Anna > Build Scenes  ->  MainMenu, Chapter1_MyDarling, Chapter2_TheDreamPalace,
//                                 Chapter3_Nikolai, and the Build Settings list.
public static class ChapterSceneBuilder
{
    const string Base = "Assets/Scenes/_Source_RoomAndDreamPalace.unity";   // the hand-built room + dream palace every chapter is derived from
    const string Story = "Assets/Resources/Story/";

    [MenuItem("Dear Anna/Build Scenes")]
    public static void BuildAll()
    {
        EnsureWakeUpMaterial();
        BuildChapter(1, "Assets/Scenes/Chapter1_MyDarling.unity");
        BuildChapter(2, "Assets/Scenes/Chapter2_TheDreamPalace.unity");
        BuildChapter(3, "Assets/Scenes/Chapter3_Nikolai.unity");
        BuildMenu("Assets/Scenes/MainMenu.unity");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Chapter1_MyDarling.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Chapter2_TheDreamPalace.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Chapter3_Nikolai.unity", true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[ChapterSceneBuilder] Built all scenes.");
    }

    // ------------------------------------------------------------------ helpers
    static T A<T>(string path) where T : Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) Debug.LogWarning("[ChapterSceneBuilder] Missing asset " + path);
        return a;
    }
    static DialogueData Dlg(string id) => A<DialogueData>(Story + "Dialogues/" + id + ".asset");
    static LetterData Letter(string id) => A<LetterData>(Story + "Letters/" + id + ".asset");
    static ReplyLetterData Reply(string id) => A<ReplyLetterData>(Story + "Replies/" + id + ".asset");
    static BookNoteData Book(string id) => A<BookNoteData>(Story + "Books/" + id + ".asset");

    static GameObject Find(string name)
    {
        var all = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene.IsValid() && g.name == name).ToList();
        if (all.Count == 0) Debug.LogWarning("[ChapterSceneBuilder] Missing object " + name);
        return all.FirstOrDefault();
    }

    static GameObject Child(Transform parent, string name, Vector3 pos, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(euler);
        return go;
    }

    static T Add<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();

    // ------------------------------------------------------------------ chapters
    static void BuildChapter(int chapter, string path)
    {
        var scene = EditorSceneManager.OpenScene(Base, OpenSceneMode.Single);
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene == scene))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

        var rig = new GameObject("StoryRig");
        var bedHead = Child(rig.transform, "BedHead", new Vector3(-2.5f, 1f, -2.25f), Vector3.zero).transform;
        var stand = Child(rig.transform, "StandPoint", new Vector3(-1.25f, 1f, -1.55f), Vector3.zero).transform;
        var door = Find("AnimatedDoor").GetComponent<DreamDoor>();
        // The door frame's mesh collider has a sill and a lintel (1.90 m) lower than the
        // player's capsule plus its skin (1.91 m). Coming back from the palace he jammed
        // under it 30 cm short of the doorway, so the door never slammed and he never woke.
        // The walls either side already close off the opening; the frame is only to look at.
        var frameT = door.transform.Find("Door Frame");
        var frameCol = frameT != null ? frameT.GetComponent<MeshCollider>() : null;
        if (frameCol != null) Object.DestroyImmediate(frameCol);
        var chandelier = Find("Chandelier");
        var sway = Add<ChandelierSway>(chandelier);
        var flicker = Add<ChandelierFlicker>(chandelier);
        var chandLight = chandelier.GetComponentInChildren<Light>();
        var envelope = A<GameObject>("Assets/ExternalModels/Envelope/EnvelopeRoot.prefab");

        PolishWorld();
        var stand_ = BuildBookStand(rig.transform);
        BuildBookWriter(rig.transform, stand_);

        var typewriter = Find("TypewriterReal").GetComponent<TypewriterInteract>();
        typewriter.replies = chapter == 1 ? new[] { Reply("Reply1_Anna"), Reply("Reply2_Nikolai") }
                           : chapter == 3 ? new[] { Reply("Final_Anna_Home"), Reply("Final_Anna_Fight") }
                           : new ReplyLetterData[0];

        // The wall clock and the wind at the window: the room's own sounds.
        var windEmitter = Child(rig.transform, "WindowDraught", new Vector3(0f, 1.8f, 2.8f), Vector3.zero);
        var we = Add<AmbientEmitter>(windEmitter); we.clip = "winter_wind"; we.loop = true; we.volume = 0.25f; we.maxDistance = 6f; we.onlyWhenAwake = true;

        ChapterDirector director = null;
        if (chapter == 1)
        {
            var d = rig.AddComponent<Chapter1Director>();
            d.prologue = new[]
            {
                "St. Petersburg, 1909.\n\nThe light is dim. The electricity barely runs.",
                "In 1905, Stanislav Alexandrovich wrote for every party that wanted the Tsar gone.\n\nAfter the Manifesto, they arrested him and sentenced him to be shot.",
                "At the last moment, the Tsar commuted the sentence:\nthree years of hard labour in Siberia.\n\nHe came back alive, and with his nerves in pieces.",
                "His wife, Anna Ivanovna, took their daughters, Ekaterina and Olga, to her uncle's house in Moscow.\n\nStanislav rents a single room in a tenement across the city, and keeps to himself."
            };
            d.prologueImages = new[] { null, A<Texture2D>("Assets/Textures/DreamExhibits/HQ/BloodySunday_Kossak.jpg"), A<Texture2D>("Assets/Textures/DreamExhibits/HQ/Siberia_Exile.jpg"), null };
            d.wakeThought = Dlg("C1_Wake"); d.noticeLetterThought = Dlg("C1_NoticeLetter");
            d.afterNikolaiThought = Dlg("C1_AfterNikolai"); d.afterBookThought = Dlg("C1_AfterBook");
            d.firstNightmare = A<VideoClip>("Assets/Video/Dream1_POV.mp4");
            d.afterNightmareThought = Dlg("C1_AfterNightmare"); d.daysLaterThought = Dlg("C1_DaysLater"); d.afterYakovThought = Dlg("C1_AfterYakov");
            d.chapterTitle = "My Darling";
            d.epigraph = "Without knowing what I am and why I am here, life's impossible; and that I can't know, and so I can't live.";
            d.titleMusic = A<AudioClip>("Assets/Audio/chopin_nocturne_op9_no2.mp3");
            d.bedHead = bedHead; d.standPoint = stand; d.bedroomDoor = door;
            director = d;

            var letters = Child(rig.transform, "Letters", Vector3.zero, Vector3.zero);
            Delivery(letters, "Letter1_Anna", envelope, new[] { "ch1_started" }, null, true, "", new Vector3(-0.35f, 0.03f, -2.45f));
            Delivery(letters, "Letter2_Anna_Home", envelope, new[] { "daysPassed" }, new[] { "choseFight" }, false, "door_knock", new Vector3(0.05f, 0.05f, -2.45f));
            Delivery(letters, "Letter2_Anna_Fight", envelope, new[] { "daysPassed" }, new[] { "choseHome" }, false, "door_knock", new Vector3(0.05f, 0.05f, -2.45f));
            Delivery(letters, "Note1_Yakov", envelope, new[] { "annaLetter2Read" }, null, false, "", new Vector3(0.3f, 0.05f, -2.4f));
        }
        else if (chapter == 2)
        {
            var d = rig.AddComponent<Chapter2Director>();
            d.chapterTitle = "The Dream Palace";
            d.epigraph = "All happy families are alike; each unhappy family is unhappy in its own way.";
            d.titleMusic = A<AudioClip>("Assets/Audio/chopin_prelude_op28_no1.mp3");
            d.bedHead = bedHead; d.standPoint = stand; d.bedroomDoor = door;
            d.chandelierFlicker = flicker; d.chandelierSway = sway;
            d.openingThought = Dlg("C2_Opening"); d.afterWakingThought = Dlg("C2_AfterWaking"); d.afterYakovThought = Dlg("C2_AfterYakov");
            d.escape = BuildEscape(rig.transform, door, chandLight);
            d.safeTrigger = SafeTrigger("Press E to try your father's safe", new[] { "dream2Begun" }, new[] { "wakeUpSeen" });
            director = d;

            // Stepping through the door, and approaching the safe.
            Zone(rig.transform, "PalaceEntry", new Vector3(0f, 1f, -4.3f), new Vector3(3.2f, 2.5f, 1.2f), new[] { "dream2Begun" }, Dlg("C2_EnterPalace"), new[] { "enteredPalace" });
            Zone(rig.transform, "NearSafe", new Vector3(-4.3f, 1f, -12.0f), new Vector3(2.4f, 2.5f, 2.6f), new[] { "enteredPalace" }, Dlg("C2_NearSafe"), null);

            var letters = Child(rig.transform, "Letters", Vector3.zero, Vector3.zero);
            var yd = Delivery(letters, "Note2_Yakov", envelope, new[] { "wokeFromPalace" }, null, false, "door_knock", new Vector3(0.05f, 0.05f, -2.45f));
            yd.delay = 4f;
        }
        else
        {
            var d = rig.AddComponent<Chapter3Director>();
            d.chapterTitle = "Nikolai";
            d.epigraph = "And the light by which she had read the book filled with troubles, falsehoods, sorrow, and evil, flared up more brightly than ever before, lighted up for her all that had been in darkness, flickered, began to grow dim, and was quenched for ever.";
            d.titleMusic = A<AudioClip>("Assets/Audio/chopin_nocturne_op9_no2.mp3");
            d.bedHead = bedHead; d.standPoint = stand; d.bedroomDoor = door;
            d.chandelierFlicker = flicker; d.chandelierSway = sway;
            d.writing = BuildEscape(rig.transform, door, chandLight);
            d.safeTrigger = SafeTrigger("Press E to open your father's safe", new[] { "ch3_started" }, new[] { "safeOpened" });
            d.openingThought = Dlg("C3_Opening"); d.safeOpenThought = Dlg("C3_SafeOpen"); d.arrivalThought = Dlg("C3_Arrival");
            d.rememberingThought = Dlg("C3_Remembering"); d.dawnThought = Dlg("C3_Dawn"); d.afterFinalLetterThought = Dlg("C3_AfterFinal");
            d.endingHome = "In March, Yakov carried a single suitcase to the Nikolaevsky Station and put his cousin on the Moscow train.\n\nAnna was waiting on the platform with both girls. Olya hid behind her mother's coat for a long moment, deciding something.\n\nThen she came out.";
            d.endingFight = "Stanislav finished the book in the spring. Yakov carried it to Moscow a few pages at a time, folded into the mail sacks of the night train.\n\nIn April there was a knock at the door, and it was not Yakov's knock.\n\nHe opened it anyway.";
            NikolaiSetup(rig.transform, d);
            director = d;
        }
        director.chapter = chapter;
        director.epigraphSource = "Leo Tolstoy, Anna Karenina";

        // Rendering polish shared by every chapter.
        var camData = Find("PlayerCamera").GetComponent<UniversalAdditionalCameraData>();
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camData.antialiasingQuality = AntialiasingQuality.High;
        var dreamFx = new GameObject("DreamLens");
        dreamFx.transform.SetParent(rig.transform, false);
        var vol = dreamFx.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 5f; vol.weight = 0f;
        vol.sharedProfile = A<VolumeProfile>("Assets/Settings/Vol_Dream.asset");
        dreamFx.AddComponent<DreamPostFX>();
        var bulb = chandLight;
        if (bulb != null) { bulb.shadows = LightShadows.Soft; bulb.shadowStrength = 0.85f; }

        EditorSceneManager.SaveScene(scene, path, true);
        Debug.Log("[ChapterSceneBuilder] Saved " + path);
    }

    static LetterDelivery Delivery(GameObject parent, string letterId, GameObject envelope, string[] req, string[] blocked, bool onFloor, string knock, Vector3 to)
    {
        var go = new GameObject("Deliver_" + letterId);
        go.transform.SetParent(parent.transform, false);
        var d = go.AddComponent<LetterDelivery>();
        d.letter = Letter(letterId); d.envelopePrefab = envelope;
        d.requiredFlags = req; d.blockedByFlags = blocked ?? new string[0];
        d.alreadyOnFloor = onFloor; d.knockSfx = knock;
        d.slideFrom = new Vector3(to.x, 0.05f, -3.05f); d.slideTo = to;
        return d;
    }

    static NarrativeTrigger Zone(Transform parent, string name, Vector3 center, Vector3 size, string[] req, DialogueData thought, string[] flags)
    {
        var go = Child(parent, name, center, Vector3.zero);
        var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var t = go.AddComponent<NarrativeTrigger>();
        t.mode = NarrativeTrigger.Mode.ZoneEnter; t.requiredFlags = req; t.thought = thought; t.flagsToSet = flags ?? new string[0];
        t.prompt = "";
        return t;
    }

    static NarrativeTrigger SafeTrigger(string prompt, string[] req, string[] blocked)
    {
        var safe = Find("RetrofittedSafe (was tv)");
        var pn = safe.GetComponent<PaintingNarration>();
        if (pn != null) Object.DestroyImmediate(pn);   // the safe is no longer just looked at
        var t = Add<NarrativeTrigger>(safe);
        t.mode = NarrativeTrigger.Mode.Interact; t.prompt = prompt; t.requiredFlags = req; t.blockedByFlags = blocked;
        t.interactDistance = 2.6f; t.gazeRadius = 0.2f;
        return t;
    }

    static DreamEscapeSequence BuildEscape(Transform parent, DreamDoor door, Light chandLight)
    {
        var go = new GameObject("DreamEscape");
        go.transform.SetParent(parent, false);
        var e = go.AddComponent<DreamEscapeSequence>();
        var dream = Find("DreamRoom").transform;
        e.dreamRoot = dream; e.wallsRoot = dream.Find("Walls"); e.floorsRoot = dream.Find("Floors");
        e.extraLights = chandLight != null ? new[] { chandLight } : new Light[0];
        e.door = door; e.doorPoint = door.transform; e.intoBedroom = Vector3.forward;
        e.safe = Find("RetrofittedSafe (was tv)").transform;
        e.wakeUpMaterials = new[] { 0, 1, 2 }.Select(i => A<Material>("Assets/Materials/WakeUp_Decal_" + i + ".mat")).ToArray();
        e.decalAspect = 2.046f;
        e.wakeUpVoice = Dlg("C2_WakeUpVoice");
        return e;
    }

    // ------------------------------------------------------------------ the book stand & writing book
    static BookStand BuildBookStand(Transform parent)
    {
        var go = new GameObject("BookStand");
        go.transform.SetParent(parent, false);
        var stand = go.AddComponent<BookStand>();
        var names = new[] { "book_1", "book_2", "book_4", "book_5", "book_6", "book_3" };
        var templates = new List<GameObject>();
        foreach (var n in names)
        {
            var src = Find(n);
            if (src == null) continue;
            var t = Object.Instantiate(src, go.transform);
            t.name = "Template_" + n;
            foreach (var c in t.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            t.SetActive(false);
            templates.Add(t);
        }
        stand.bookModels = templates.ToArray();

        // Books stand on top of the bookcase by the window, spines to the room.
        var shelfTop = 1.80f;
        var first = templates.Count > 0 ? templates[0] : null;
        Quaternion rot = first != null ? Quaternion.Euler(0f, 180f, 0f) * first.transform.rotation : Quaternion.Euler(0f, -90f, 0f);
        float lift = 0.1f;
        if (first != null)
        {
            first.SetActive(true);
            var b = first.GetComponentInChildren<Renderer>().bounds;
            lift = first.transform.position.y - b.min.y;
            first.SetActive(false);
        }
        var slot = Child(go.transform, "FirstSlot", new Vector3(-2.98f, shelfTop + lift, 1.2f), rot.eulerAngles);
        stand.firstSlot = slot.transform;
        stand.slotStep = Quaternion.Inverse(rot) * new Vector3(0f, 0f, 0.07f);
        return stand;
    }

    static void BuildBookWriter(Transform parent, BookStand stand)
    {
        var src = Find("book_7") ?? Find("book_3");
        var book = Object.Instantiate(src, parent);
        book.name = "WritingBook";
        foreach (var c in book.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        book.transform.position = new Vector3(-0.45f, 0.78f, 2.38f);
        book.transform.rotation = Quaternion.Euler(90f, 0f, 15f) ;
        var bc = book.AddComponent<BoxCollider>();
        var w = book.AddComponent<BookWriter>();
        w.stand = stand;
        w.notes = new[] { Book("Book1_TheWriter"), Book("Book2_TheCorridor"), Book("Book3_Moscow"), Book("Book4_WakeUp"), Book("Book5_Kolya") };
    }

    // ------------------------------------------------------------------ the dream palace, polished
    static void PolishWorld()
    {
        string hq = "Assets/Textures/DreamExhibits/HQ/";
        Frame("painting_1", hq + "Arrest_Repin.jpg", "The arrest", "They came for me at four in the morning, the way they come for everyone. The man reading the order never once looked up from the paper.");
        Frame("painting_2", hq + "Family_1900.jpg", "Father's photograph", "Father's one photograph of all of us. He made Kolya and me stand on either side of him, so that neither of us could leave the frame.");
        Frame("painting_3", hq + "October17_Repin.jpg", "October, 1905", "The day of the Manifesto. The whole city in the streets, strangers kissing, red flags on the Nevsky. A man who is forced to sign something won't take long to break it. I said so then. Nobody wanted to hear it.");
        Frame("painting_5", hq + "Gathering_Repin.jpg", "The gathering", "The night I met Anna. A cellar full of smoke and argument, and she was the one running it. We talked about Tolstoy until the lamp went out. We both thought him too hopeful.");
        Frame("painting_4", hq + "AnnasFather.jpg", "Anna's father", "Anna's father, photographed in the prison shirt. A scholar. They shot him for what he wrote, and she has been writing it ever since.");
        Frame("painting_6", hq + "Kara_3495.jpg", "Kara", "Kara. They photographed us on the first day and gave me a number instead of a name. For three years I answered to it.");
        Frame("photo_3", hq + "Mother.jpg", "Mother", "Mother. 'You can't break an axe with a whip,' she used to say. Плетью обуха не перешибёшь. I spent my youth proving her wrong. Siberia proved her right.");
        Frame("photo_4", hq + "Brothers_SailorSuits.jpg", "Kolya and me", "Kolya and me, in those ridiculous sailor suits. He beat me at draughts that afternoon and cried anyway, because he knew I had let him.");

        Narrate("FlowersInVase", "Anna's flowers", "Anna's flowers. The only thing in this room that still has its colour. She says whoever keeps a flower alive has God on their side. I water them every morning, just in case.");
        Narrate("PinkFlowersPot", "The flowers, again", "The same pot of flowers, again. Anna says whoever takes care of a flower has God on their side. I have counted them. There are always ten.");

        Keep("PocketWatch", "pocket_watch", "Father's pocket watch", "Father's pocket watch. It stopped somewhere in Siberia, and I have never had it mended.");
        Keep("WeddingRing", "wedding_ring", "Anna's ring", "Anna's ring. She took it off the day they shot her father; she said joy and grief shouldn't share a hand. She gave it to me when they sentenced me.");
        Keep("PamphletBook", "pamphlet", "My pamphlet", "My own pamphlet, the one that put me on the list. I used to believe the words were worth whatever came after them.");

        // The room's own sounds: both wall clocks tick.
        foreach (var clockName in new[] { "clock_wall (1)", "clock_wall" })
        {
            var clock = Find(clockName);
            if (clock == null) continue;
            var ae = Add<AmbientEmitter>(clock);
            ae.clip = "clock_tick"; ae.interval = 1f; ae.volume = 0.28f; ae.maxDistance = 6.5f;
        }

        // "The light is dim, the electricity barely running": a weaker, warmer bulb.
        var bulb = Find("ChandelierLight");
        if (bulb != null) { var l = bulb.GetComponent<Light>(); l.intensity = 4.2f; l.color = new Color(1f, 0.86f, 0.68f); }

        // The wedding portrait in the bedroom is only to be looked at: no narration (the
        // user's choice). Whatever the source scene carries is switched off in every chapter.
        var portrait = Find("Portrait_StanislavAndAnna");
        var portraitNarration = portrait != null ? portrait.GetComponent<PaintingNarration>() : null;
        if (portraitNarration != null) portraitNarration.enabled = false;

        // The lamp pressed against the east wall burned that corner white.
        var hot = Find("Point Light (11)");
        if (hot != null) hot.GetComponent<Light>().intensity = 1.6f;
    }

    static void Frame(string name, string texPath, string display, string narration)
    {
        var go = Find(name);
        if (go == null) return;
        var fp = go.GetComponent<FramePicture>();
        var tex = A<Texture2D>(texPath);
        if (fp != null && tex != null)
        {
            fp.image = tex;
            fp.brightness = 0.92f;
            fp.marginFactor = 0.9f;
            fp.focusPoint = new Vector2(0.5f, 0.55f);
            fp.showFullImage = false;
            fp.narration = "";
            fp.Apply();
        }
        Narrate(name, display, narration);
    }

    static void Narrate(string name, string display, string narration)
    {
        var go = Find(name);
        if (go == null) return;
        var pn = Add<PaintingNarration>(go);
        pn.displayName = display;
        pn.narration = narration;
        pn.displayDuration = Mathf.Clamp(narration.Length * 0.06f, 6f, 11f);
        if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
    }

    static void Keep(string name, string itemId, string display, string narration)
    {
        var go = Find(name);
        if (go == null) return;
        var io = go.GetComponent<InspectableObject>();
        if (io == null) return;
        io.itemId = itemId; io.displayName = display; io.narration = narration;
    }

    // ------------------------------------------------------------------ chapter three
    static void NikolaiSetup(Transform parent, Chapter3Director d)
    {
        var safe = Find("RetrofittedSafe (was tv)").transform;
        var contents = new GameObject("SafeContents");
        contents.transform.SetParent(parent, false);
        // Inside the safe, on its floor, just behind the door.
        var baseBounds = safe.Find("SafeBase").GetComponent<Renderer>().bounds;
        Vector3 top = new Vector3(baseBounds.center.x + 0.06f, baseBounds.center.y - 0.16f, baseBounds.center.z);
        d.safeDoor = safe.Find("SafeDoor");
        var wheel = safe.Find("SafeWheel");
        if (wheel != null && d.safeDoor != null) wheel.SetParent(d.safeDoor, true);   // the dial swings with the door

        // The note on the safe: a folded sheet, read where it lies.
        var note = GameObject.CreatePrimitive(PrimitiveType.Quad);
        note.name = "KolyasNote";
        note.transform.SetParent(contents.transform, false);
        note.transform.position = top + new Vector3(0.02f, 0.005f, 0.07f);
        note.transform.rotation = Quaternion.Euler(90f, 95f, 0f);
        note.transform.localScale = new Vector3(0.12f, 0.16f, 1f);
        Object.DestroyImmediate(note.GetComponent<Collider>());
        note.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.2f);
        note.GetComponent<Renderer>().sharedMaterial = PaperMaterial();
        var take = note.AddComponent<NarrativeTrigger>();
        take.mode = NarrativeTrigger.Mode.Interact; take.prompt = "Press E to take the note"; take.requiredFlags = new[] { "safeOpened" };
        take.interactDistance = 2.4f; take.gazeRadius = 0.12f;
        d.noteInSafe = take;
        d.safeContents = contents;

        // The revolver lies in the safe beside the note.
        // Lying on its side beside the note, barrel across the safe so its profile faces him.
        Pistol(contents.transform, top + new Vector3(-0.02f, 0f, -0.11f), top.y - 0.01f, 96f);

        var room = BuildNikolaisRoom(parent);
        d.nikolaiRoomSpawn = room.transform.Find("Spawn");
        d.nikolaiNote = room.GetComponentInChildren<ReadableNote>(true);
        d.nikolaiNote.letter = Letter("Note_Nikolai");
        d.nikolaiNote.requiredFlags = new[] { "inNikolaiRoom", "facedTruth" };
        d.nikolaiNote.prompt = "Press E to read Kolya's note";
        var papers = d.nikolaiNote.gameObject.AddComponent<NarrativeTrigger>();
        papers.mode = NarrativeTrigger.Mode.Interact; papers.prompt = "Press E -- Kolya's papers";
        papers.requiredFlags = new[] { "inNikolaiRoom", "deniedTruth" }; papers.thought = Dlg("C3_KolyasPapers");
        papers.interactDistance = 2.2f; papers.gazeRadius = 0.12f;
        d.stains = room.GetComponentsInChildren<CleanableStain>(true);
        d.derangedArrival = Dlg("C3_DerangedArrival"); d.derangedDone = Dlg("C3_DerangedDone");
        d.endingDeranged = "Stanislav kept his brother's room clean all that winter, and wrote to him every Sunday.\n\n" +
                           "Yakov carried the letters as far as his coat pocket, and no further.\n\n" +
                           "Anna's last letter came in March. He put it with the others, to answer when he was better.";
    }

    const string PH = "Assets/ExternalModels/PolyHavenNikolai/";
    static readonly Vector3 RoomOrigin = new Vector3(24f, 0f, -34f);
    static float FloorTop;

    // Nikolai's room on Vasilievsky Island. Shell from the same imported period kit as the
    // dream palace (walls, floor, ceiling), furnished with CC0 Poly Haven models: an iron
    // bed, a cabinet, a table with an oil lamp, a chair knocked over. One lamp. The note on
    // the floor beside him. His blood on the ColorKeep layer, the only colour in the room.
    static GameObject BuildNikolaisRoom(Transform parent)
    {
        var root = new GameObject("NikolaisRoom");
        root.transform.SetParent(parent, false);
        root.transform.position = RoomOrigin;
        Vector3 O = RoomOrigin;

        // Shell: 2 x 2 floor and ceiling tiles, two wall panels on each side.
        var floorSrc = Find("floor_big"); var ceilSrc = Find("ceiling_big"); var wallSrc = Find("wall_default 1");
        FloorTop = O.y + Bounds(floorSrc).max.y - floorSrc.transform.position.y;   // the kit's floor tiles are 4 cm thick
        for (int ix = 0; ix < 2; ix++)
            for (int iz = 0; iz < 2; iz++)
            {
                Vector3 c = O + new Vector3(ix == 0 ? -1.255f : 1.255f, 0f, iz == 0 ? -1.255f : 1.255f);
                Copy(floorSrc, root.transform, c, floorSrc.transform.rotation);
                Copy(ceilSrc, root.transform, c + Vector3.up * 2.79f, ceilSrc.transform.rotation);
            }
        // (inner face direction, rotation that faces the kit's moulding inward)
        var sides = new[]
        {
            (new Vector3(0, 0, -1), 0f), (new Vector3(0, 0, 1), 180f), (new Vector3(-1, 0, 0), 90f), (new Vector3(1, 0, 0), 270f)
        };
        foreach (var (outward, yaw) in sides)
            for (int i = 0; i < 2; i++)
            {
                Vector3 along = new Vector3(Mathf.Abs(outward.z), 0f, Mathf.Abs(outward.x));
                Vector3 target = O + outward * 2.55f + along * (i == 0 ? -1.2f : 1.2f) + Vector3.up * 1.41f;
                var w = Copy(wallSrc, root.transform, Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
                AlignCenter(w, target);
            }

        // Furniture.
        // His bed: the sheets thrown back, the way a man leaves a bed he means to come back to.
        var bedSrc = A<GameObject>("Assets/ExternalModels/RealBedNew_1/RealBedNew.prefab");
        var bed = (GameObject)PrefabUtility.InstantiatePrefab(bedSrc, root.transform);
        bed.name = "KolyasBed";
        // Headboard to the north wall (the model's headboard is at its -Z end), and the
        // proportions of a real narrow bed: the source model is short and wide.
        bed.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * bedSrc.transform.rotation;
        ScaleToWorldSize(bed, new Vector3(1.0f, 0.95f, 2.05f));
        bed.transform.position = O + new Vector3(-1.6f, 0f, 1.0f);
        SitOnFloorAgainst(bed, O + new Vector3(-2.4f, 0f, 0f), Vector3.left);
        bed.transform.position += Vector3.forward * (O.z + 2.35f - Bounds(bed).max.z);   // into the corner
        var cabinet = PlaceModel(root.transform, PH + "vintage_cabinet_01/vintage_cabinet_01_1k.fbx", "Cabinet", O + new Vector3(1.0f, 0f, 2.1f), new Vector3(0f, 180f, 0f), 1f, false);
        SitOnFloorAgainst(cabinet, O + new Vector3(0f, 0f, 2.4f), Vector3.forward);
        var table = PlaceModel(root.transform, PH + "painted_wooden_table/painted_wooden_table_1k.fbx", "Table", O + new Vector3(1.55f, 0f, -0.5f), new Vector3(0f, 90f, 0f), 1f, false);
        SitOnFloorAgainst(table, O + new Vector3(2.4f, 0f, 0f), Vector3.right);
        float tableTop = Bounds(table).max.y;
        var lamp = PlaceModel(root.transform, PH + "vintage_oil_lamp/vintage_oil_lamp_1k.fbx", "OilLamp", Bounds(table).center + Vector3.up * 0.0f, Vector3.zero, 1f, false);
        DropOnto(lamp, tableTop);
        var chair = PlaceModel(root.transform, PH + "WoodenChair_01/WoodenChair_01_1k.fbx", "ChairKnockedOver", O + new Vector3(1.35f, 0f, -1.35f), new Vector3(-88f, 70f, 0f), 1f, false);
        DropOnto(chair, FloorTop);

        // The only light: the oil lamp, low and warm, and a cold trace of window light.
        var lampLight = new GameObject("LampLight").AddComponent<Light>();
        lampLight.transform.SetParent(root.transform, false);
        lampLight.transform.position = Bounds(lamp).center + Vector3.up * 0.12f;
        lampLight.type = LightType.Point; lampLight.range = 6f; lampLight.intensity = 2.8f;   // enough to read the blood by
        lampLight.color = new Color(0.98f, 0.95f, 0.9f); lampLight.shadows = LightShadows.Soft;   // near-white: the ColorKeep layer would show any tint
        var fill = new GameObject("NightFill").AddComponent<Light>();
        fill.transform.SetParent(root.transform, false);
        fill.transform.position = O + new Vector3(-1.5f, 2.4f, -1.8f);
        fill.type = LightType.Point; fill.range = 5.5f; fill.intensity = 0.6f; fill.color = new Color(0.9f, 0.9f, 0.92f);

        // Kolya. He sat on the edge of the bed. The spray is on the wall above it, and he
        // lies on the floor beside it in his own blood, which has run across the boards
        // toward the door.
        var bedB = Bounds(bed);
        float westWall = float.MaxValue;
        foreach (Transform w in root.transform)
            if (w.name.StartsWith("wall_default") && Bounds(w.gameObject).center.x < O.x) westWall = Mathf.Min(westWall, Bounds(w.gameObject).max.x);
        if (westWall == float.MaxValue) westWall = O.x - 2.4f;

        var headAt = new Vector3(bedB.max.x + 0.2f, FloorTop, bedB.center.z - 0.1f);
        var bodySlot = Child(root.transform, "NikolaiBody", headAt, Vector3.zero);
        var bodyModel = A<GameObject>("Assets/ExternalModels/Nikolai/Nikolai.fbx");
        if (bodyModel != null)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyModel, bodySlot.transform);
            body.name = "Nikolai";
            body.transform.localRotation = Quaternion.Euler(0f, BodyYaw, 0f) * bodyModel.transform.rotation;
            body.transform.localPosition = Vector3.zero;
            // On the floor, his head by the bed (the model's low-x end after the turn).
            var bb = Bounds(body);
            body.transform.position += new Vector3(headAt.x - bb.min.x, FloorTop - bb.min.y + 0.005f, headAt.z - bb.center.z);
            NikolaiMaterials(body);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 8;   // ColorKeep: grey cloth, red blood
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        var floorThought = Dlg("C3_CleanFloor"); var wallThought = Dlg("C3_CleanWall"); var bedThought = Dlg("C3_CleanBed"); var dropThought = Dlg("C3_CleanDrops");
        Stain(BloodDecal(root.transform, "BloodPool", "Assets/Textures/Nikolai/BloodPool.png", headAt + new Vector3(0.85f, 0.004f, -0.3f), Quaternion.Euler(90f, 120f, 0f), new Vector2(2.8f, 1.4f)), "Hold E to scrub the floor", 4, floorThought);
        // The pool also spreads from his head toward the door -- the side he is seen from --
        // so it is not hidden under him. A little higher than the main pool, so the two
        // overlapping decals never flicker against each other.
        Stain(BloodDecal(root.transform, "BloodSpread", "Assets/Textures/Nikolai/BloodPool.png", headAt + new Vector3(0.1f, 0.005f, -0.5f), Quaternion.Euler(90f, 90f, 0f), new Vector2(1.8f, 0.9f)), "Hold E to scrub the floor", 3, null);
        Stain(BloodDecal(root.transform, "BloodUnderBed", "Assets/Textures/Nikolai/BloodPool.png", new Vector3(bedB.max.x - 0.1f, FloorTop + 0.005f, bedB.center.z + 0.5f), Quaternion.Euler(90f, 200f, 0f), new Vector2(1.2f, 0.6f)), "Hold E to scrub under the bed", 2, bedThought);
        Stain(BloodDecal(root.transform, "BloodDrops", "Assets/Textures/Nikolai/BloodDrops.png", headAt + new Vector3(0.95f, 0.006f, 0.6f), Quaternion.Euler(90f, 30f, 0f), new Vector2(1.3f, 1.3f)), "Hold E to scrub the floor", 2, null);
        Stain(BloodDecal(root.transform, "BloodDrops2", "Assets/Textures/Nikolai/BloodDrops.png", headAt + new Vector3(1.7f, 0.006f, -1.0f), Quaternion.Euler(90f, 160f, 0f), new Vector2(1.0f, 1.0f)), "Hold E to scrub the floor", 2, dropThought);
        Stain(BloodDecal(root.transform, "BloodOnWall", "Assets/Textures/Nikolai/BloodSpatter.png", new Vector3(westWall + 0.006f, FloorTop + 1.3f, bedB.center.z - 0.1f), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.7f, 1.7f)), "Hold E to scrub the wallpaper", 3, wallThought);
        Stain(BloodDecal(root.transform, "BloodOnWall2", "Assets/Textures/Nikolai/BloodSpatter.png", new Vector3(westWall + 0.007f, FloorTop + 0.95f, bedB.center.z + 0.6f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.9f, 0.9f)), "Hold E to scrub the wallpaper", 2, null);

        Pistol(root.transform, headAt + new Vector3(0.75f, 0f, 0.5f), FloorTop, 140f);
        var bodyAt = headAt + new Vector3(0.9f, 0f, 0f);

        var note = GameObject.CreatePrimitive(PrimitiveType.Quad);
        note.name = "KolyasNote";
        Object.DestroyImmediate(note.GetComponent<Collider>());
        note.transform.SetParent(root.transform, false);
        note.transform.position = bodyAt + new Vector3(-0.75f, 0.006f, -0.35f);   // just above the floor boards
        note.transform.rotation = Quaternion.Euler(90f, -30f, 0f);
        note.transform.localScale = new Vector3(0.2f, 0.26f, 1f);
        note.GetComponent<Renderer>().sharedMaterial = PaperMaterial();
        note.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.3f);
        note.AddComponent<ReadableNote>();

        Child(root.transform, "Spawn", O + new Vector3(0.2f, 1f, -1.9f), new Vector3(0f, -14f, 0f));
        var clock = Child(root.transform, "ClockTick", O + new Vector3(1.0f, 1.6f, 2.2f), Vector3.zero);
        var ce = clock.AddComponent<AmbientEmitter>(); ce.clip = "clock_tick"; ce.interval = 1f; ce.volume = 0.35f; ce.maxDistance = 7f;
        return root;
    }

    static GameObject Copy(GameObject src, Transform parent, Vector3 pos, Quaternion rot)
    {
        var c = Object.Instantiate(src, parent);
        c.transform.SetPositionAndRotation(pos, rot);
        return c;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void AlignCenter(GameObject go, Vector3 target) => go.transform.position += target - Bounds(go).center;

    // Non-uniform scale expressed in world axes, whatever the model's root rotation is.
    static void ScaleToWorldSize(GameObject go, Vector3 worldSize)
    {
        var b = Bounds(go);
        Vector3 ratio = new Vector3(worldSize.x / b.size.x, worldSize.y / b.size.y, worldSize.z / b.size.z);
        Vector3 s = go.transform.localScale;
        for (int i = 0; i < 3; i++)
        {
            Vector3 axis = go.transform.rotation * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
            Vector3 a = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            float r = a.x >= a.y && a.x >= a.z ? ratio.x : a.y >= a.z ? ratio.y : ratio.z;
            s[i] *= r;
        }
        go.transform.localScale = s;
    }

    // Puts a model on the floor (y = 0 at the room's origin) with its back against a wall.
    static void SitOnFloorAgainst(GameObject go, Vector3 wallPoint, Vector3 wallDir)
    {
        var b = Bounds(go);
        Vector3 shift = new Vector3(0f, FloorTop - b.min.y, 0f);
        float extent = Vector3.Dot(b.extents, new Vector3(Mathf.Abs(wallDir.x), 0, Mathf.Abs(wallDir.z)));
        float centerAlong = Vector3.Dot(b.center, wallDir);
        float wallAlong = Vector3.Dot(wallPoint, wallDir) - 0.06f;
        shift += wallDir * (wallAlong - extent - centerAlong);
        go.transform.position += shift;
    }

    // Poly Haven's service pistol is a parts sheet: two complete pistols (_a, _b), two
    // magazines and a loose round, laid out side by side and standing on end. Keep the one
    // assembled pistol (_a), lay it flat on its side (whichever quarter-turn leaves it
    // lowest, barrel along x), then turn it to `yaw` and set it down at `centre`.
    static GameObject Pistol(Transform parent, Vector3 centre, float surfaceY, float yaw)
    {
        var go = PlaceModel(parent, PH + "service_pistol/service_pistol_1k.fbx", "Revolver", centre, Vector3.zero, 1f, true);
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t != go.transform && !t.name.EndsWith("_a")) t.gameObject.SetActive(false);
        Quaternion src = go.transform.rotation, best = src;
        float bestScore = float.MaxValue;
        for (int x = 0; x < 4; x++)
            for (int z = 0; z < 4; z++)
            {
                go.transform.rotation = Quaternion.Euler(x * 90f, 0f, z * 90f) * src;
                var b = Bounds(go);
                float score = Mathf.Round(b.size.y * 1000f) + (b.size.x >= b.size.z ? 0f : 0.5f);
                if (score < bestScore) { bestScore = score; best = go.transform.rotation; }
            }
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * best;
        var c = Bounds(go).center;
        go.transform.position += new Vector3(centre.x - c.x, 0f, centre.z - c.z);
        DropOnto(go, surfaceY);
        return go;
    }

    static void DropOnto(GameObject go, float surfaceY) => go.transform.position += Vector3.up * (surfaceY + RoomOrigin.y * 0f - Bounds(go).min.y);

    // Instantiates a Poly Haven FBX and gives every part a URP material built from its
    // diffuse texture (the FBX ships without URP materials).
    static GameObject PlaceModel(Transform parent, string fbxPath, string name, Vector3 pos, Vector3 euler, float scale, bool small)
    {
        var src = A<GameObject>(fbxPath);
        if (src == null) return new GameObject(name);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
        go.name = name;
        go.transform.position = pos;
        // Keep the FBX's own axis correction (Blender exports carry a root rotation).
        go.transform.rotation = Quaternion.Euler(euler) * src.transform.rotation;
        go.transform.localScale *= scale;
        string dir = System.IO.Path.GetDirectoryName(fbxPath).Replace('\\', '/');
        var diffuse = AssetDatabase.FindAssets("t:Texture2D", new[] { dir + "/textures" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("_diff_")).ToList();
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string key = mats[i] != null ? mats[i].name : name;
                string tex = diffuse.FirstOrDefault(p => System.IO.Path.GetFileName(p).StartsWith(key)) ?? diffuse.FirstOrDefault();
                string matPath = dir + "/" + (key + "_URP").Replace(" ", "_") + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (tex != null) m.SetTexture("_BaseMap", A<Texture2D>(tex));
                    bool glass = key.ToLower().Contains("glass") || key.ToLower().Contains("flame");
                    m.SetFloat("_Smoothness", glass ? 0.9f : small ? 0.55f : 0.3f);
                    m.SetFloat("_Metallic", key.ToLower().Contains("pistol") ? 0.8f : 0f);
                    AssetDatabase.CreateAsset(m, matPath);
                }
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
        return go;
    }

    const float BodyYaw = 90f;   // turns the model so it lies out from the bed into the room

    static GameObject BloodDecal(Transform parent, string name, string tex, Vector3 pos, Quaternion rot, Vector2 size)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name; q.layer = 8;   // ColorKeep: the only colour in the room
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.SetPositionAndRotation(pos, rot);
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = BloodMaterial(tex);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q;
    }

    // In the ending where he denies everything, every stain can be scrubbed away.
    static void Stain(GameObject decal, string prompt, int scrubs, DialogueData thought)
    {
        var c = decal.AddComponent<CleanableStain>();
        c.requiredFlags = new[] { "inNikolaiRoom", "deniedTruth" };
        c.prompt = prompt; c.scrubsNeeded = scrubs; c.thoughtWhenClean = thought;
        var bc = decal.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 1f, 0.04f);
    }

    // The body keeps its own textures, drained of every colour except red (prepared as
    // *_RedKeep textures), so on the ColorKeep layer only the blood on him shows red.
    static void NikolaiMaterials(GameObject body)
    {
        var redKeep = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ExternalModels/Nikolai" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("_RedKeep")).ToList();
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                string key = src != null ? src.name : "Body";
                string matPath = "Assets/ExternalModels/Nikolai/" + key.Replace(" ", "_").Replace(":", "_") + "_URP.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
                string tex = redKeep.FirstOrDefault(p => p.ToLower().Contains("diff") || p.ToLower().Contains("base") || p.ToLower().Contains("col")) ?? redKeep.FirstOrDefault();
                if (tex != null)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
                    if (ti != null && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
                    m.SetTexture("_BaseMap", A<Texture2D>(tex));
                }
                // Torn cloth: cut out by the alpha channel, seen from both sides.
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0f);
                m.renderQueue = (int)RenderQueue.AlphaTest;
                const string nrm = "Assets/ExternalModels/Nikolai/Textures/09_FallenVictim_Normal.exr";
                var ni = (TextureImporter)AssetImporter.GetAtPath(nrm);
                if (ni != null)
                {
                    if (ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
                    m.SetTexture("_BumpMap", A<Texture2D>(nrm)); m.EnableKeyword("_NORMALMAP");
                }
                m.SetFloat("_Smoothness", 0.22f);
                EditorUtility.SetDirty(m);
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }


    static Material BloodMaterial(string texPath)
    {
        string p = "Assets/Materials/Blood_" + System.IO.Path.GetFileNameWithoutExtension(texPath) + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        // Each blood texture comes with a normal map (the pool's raised rim, its clots, the
        // runs standing off the wallpaper) and a smoothness map (glossy where it is deep and
        // wet, matte where it has dried thin or clotted) -- see Assets/Textures/Nikolai.
        string normal = texPath.Replace(".png", "_N.png"), gloss = texPath.Replace(".png", "_MS.png");
        Import(texPath, TextureImporterType.Default, true);
        Import(normal, TextureImporterType.NormalMap, false);
        Import(gloss, TextureImporterType.Default, false);
        m.SetTexture("_BaseMap", A<Texture2D>(texPath));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f);
        m.SetTexture("_BumpMap", A<Texture2D>(normal));
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", A<Texture2D>(gloss));
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 1f);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        // Wet, but never reflecting the grey room back: pure red is the point. The lamp's
        // own highlight still slides across it.
        m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        // Only a trace of glow, so the darkest corner is never pitch black; a stronger one
        // flattened the blood into a sheet of red paint.
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", A<Texture2D>(texPath));
        m.SetColor("_EmissionColor", new Color(0.1f, 0.1f, 0.1f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.EnableKeyword("_ALPHATEST_ON");
        m.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material PaperMaterial()
    {
        const string p = "Assets/Materials/Paper_Note.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", A<Texture2D>("Assets/Textures/Letters/TranslationParchment.jpg"));
        m.SetFloat("_Smoothness", 0.1f);
        m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    // The ПРОСЫПАЙСЯ decals: the word written in blood with a finger, in three hands
    // (Assets/Textures/WakeUp, made from the user's own lettering of the word). Lit, so the
    // blood darkens with the lamps and catches their highlights where it is still wet;
    // alpha-clipped, so it draws in the opaque queue the ColorKeep pass renders; double-sided.
    // Each has a normal map (the blood stands proud of the plaster) and a smoothness map
    // (glossy where it is thick and fresh, matte where it has dried thin).
    static void EnsureWakeUpMaterial()
    {
        const string dir = "Assets/Textures/WakeUp/";
        for (int i = 0; i < 3; i++)
        {
            string albedo = dir + "WakeUp_Blood_" + i + ".png", normal = dir + "WakeUp_Blood_" + i + "_N.png", gloss = dir + "WakeUp_Blood_" + i + "_MS.png";
            Import(albedo, TextureImporterType.Default, true);
            Import(normal, TextureImporterType.NormalMap, false);
            Import(gloss, TextureImporterType.Default, false);

            string p = "Assets/Materials/WakeUp_Decal_" + i + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetTexture("_BaseMap", A<Texture2D>(albedo));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetTexture("_BumpMap", A<Texture2D>(normal));
            m.SetFloat("_BumpScale", 0.6f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", A<Texture2D>(gloss));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.7f);             // scales the map: 0.22 dried .. 0.6 wet
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            // No environment reflections: the grey probe washed a pale sheen over the whole
            // word and turned the blood pink, like plastic. The lamps' own highlights stay.
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_Cull", 0f);
            // The word glows its own blood-red, so it can be read in the dark as the lamps die
            // behind him (the emission takes the texture's colour, so each stroke keeps its
            // dark rim and its runs).
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", A<Texture2D>(albedo));
            m.SetColor("_EmissionColor", new Color(1.8f, 1.8f, 1.8f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
        }
    }

    static void Import(string path, TextureImporterType type, bool sRGB)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) { Debug.LogWarning("[ChapterSceneBuilder] Missing texture " + path); return; }
        bool cutout = type == TextureImporterType.Default && sRGB;
        if (ti.textureType == type && ti.sRGBTexture == sRGB && ti.wrapMode == TextureWrapMode.Clamp && ti.npotScale == TextureImporterNPOTScale.None
            && ti.mipMapsPreserveCoverage == cutout) return;
        ti.textureType = type;
        ti.sRGBTexture = sRGB;
        ti.alphaIsTransparency = cutout;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.npotScale = TextureImporterNPOTScale.None;   // keep every run of the blood, not a resampled copy
        ti.mipmapEnabled = true;
        // Alpha-clipped thin strokes vanish in the smaller mip levels (their averaged alpha
        // falls under the cutoff), so from across the hall the word lost whole letters.
        // Preserving coverage at the material's cutoff keeps the word whole at any distance.
        ti.mipMapsPreserveCoverage = cutout;
        ti.alphaTestReferenceValue = 0.4f;
        ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------ menu
    static void BuildMenu(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.03f, 0.028f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>();
        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        menu.music = A<AudioClip>("Assets/Audio/chopin_nocturne_op9_no2.mp3");
        EditorSceneManager.SaveScene(scene, path);
    }
}
