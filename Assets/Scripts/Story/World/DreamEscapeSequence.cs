using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The end of the second dream.
//
//   1. Stanislav tries his father's safe.
//   2. Every light in the dream cuts out -- one second of total dark.
//   3. The lights stutter back, and the walls are covered, everywhere he looks, in one
//      word written in blood-red: ПРОСЫПАЙСЯ -- "wake up". The writing sits on the
//      ColorKeep layer, so like the flowers it keeps its colour in a grey world.
//   4. He runs. Behind him the lights go out one by one, the dark following him back
//      through the hall toward the bedroom door.
//   5. The moment he is through, the door slams shut behind him -- black -- and he wakes.
//
// Lights are switched off by distance from the door: a light goes out once the player is
// well past it, and also when the creeping dark (a radius closing in on the door over
// time) reaches it -- so standing still is never safe.
public class DreamEscapeSequence : MonoBehaviour
{
    [Header("Scene")]
    public Transform dreamRoot;            // the DreamRoom hierarchy (lights + walls)
    public Transform wallsRoot;            // only these colliders receive the writing
    public Transform floorsRoot;           // their bounds define where the writing is scattered
    public Light[] extraLights;            // e.g. the bedroom chandelier, last to go
    public DreamDoor door;
    public Transform doorPoint;            // centre of the doorway
    public Vector3 intoBedroom = Vector3.forward;
    public Transform safe;

    [Header("The writing")]
    public Material wakeUpMaterial;        // alpha-clipped, on the ColorKeep layer
    public int decalCount = 70;
    public Vector2 decalWidth = new Vector2(0.9f, 1.9f);
    public float decalAspect = 3.31f;      // the source image is 1435 x 433

    [Header("Chase")]
    public float darkSpeed = 0.75f;        // metres per second the dark closes in
    public float behindMargin = 2.5f;      // a light this far behind the player goes out
    public DialogueData wakeUpVoice;

    public event Action OnEscaped;
    public bool Running { get; private set; }

    private readonly List<Light> lights = new List<Light>();
    private readonly List<float> baseIntensity = new List<float>();
    private readonly List<GameObject> decals = new List<GameObject>();
    private const int ColorKeepLayer = 8;

    void CollectLights()
    {
        lights.Clear(); baseIntensity.Clear();
        if (dreamRoot != null)
            foreach (var l in dreamRoot.GetComponentsInChildren<Light>(false))
                if (l.enabled && l.type != LightType.Directional) { lights.Add(l); baseIntensity.Add(l.intensity); }
        if (extraLights != null)
            foreach (var l in extraLights) if (l != null) { lights.Add(l); baseIntensity.Add(l.intensity); }
    }

    public void Begin()
    {
        if (Running) return;
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        Running = true;
        CollectLights();
        PlayerControl.Lock(this);
        DialogueManager.Clear();

        // 1 -- the safe's handle, the dial, nothing.
        if (safe != null) AudioManager.PlayAt("safe_latch", safe.position, 1f);
        yield return new WaitForSeconds(0.9f);
        if (safe != null) AudioManager.PlayAt("metal_click", safe.position, 0.8f);
        yield return new WaitForSeconds(0.6f);

        // 2 -- the power dies.
        AudioManager.Play("power_down", 1f);
        AudioManager.StopAllAmbience(0.05f);
        SetAll(false);
        ScreenFader.Set(0.985f);
        yield return new WaitForSeconds(1.05f);

        // 3 -- it comes back, and the walls have been written on.
        SpawnWriting();
        AudioManager.Play("power_up", 0.9f);
        for (int i = 0; i < 5; i++)
        {
            SetAll(i % 2 == 0);
            ScreenFader.Set(i % 2 == 0 ? 0f : 0.7f);
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.04f, 0.11f));
        }
        SetAll(true);
        ScreenFader.Set(0f);
        AudioManager.Play("wake_stinger", 1f);
        AudioManager.PlayRandom("glitch", 4, 0.7f);
        AudioManager.SetAmbience("dread", "dream_drone", 0.7f, 0.3f);
        AudioManager.SetAmbience("whispers", "whispers", 0.55f, 0.6f);
        AudioManager.SetAmbience("heart", "heartbeat_fast", 0.55f, 0.6f);
        StoryStateManager.Instance?.ChangeComposure(-20f);
        StoryStateManager.Set("wakeUpSeen");
        if (wakeUpVoice != null) DialogueManager.Play(wakeUpVoice);

        // 4 -- run.
        var p = PlayerControl.Player;
        if (p != null) p.canRun = true;
        PlayerControl.Unlock(this);

        float darkRadius = 0f;
        foreach (var l in lights) darkRadius = Mathf.Max(darkRadius, Dist(l.transform.position) + 1f);
        // The room's ambient fill fades with the lamps, so the dark behind him is really dark.
        Color ambient = RenderSettings.ambientLight;
        int total = Mathf.Max(1, lights.Count);
        float glitchTimer = 1.5f;

        while (true)
        {
            Vector3 pos = p != null ? p.transform.position : Vector3.zero;
            float pd = Dist(pos);
            darkRadius = Mathf.Min(darkRadius - darkSpeed * Time.deltaTime, pd + behindMargin);

            for (int i = 0; i < lights.Count; i++)
                if (lights[i] != null && lights[i].enabled && Dist(lights[i].transform.position) > darkRadius && !IsExtra(lights[i]))
                    StartCoroutine(Die(lights[i]));

            int lit = 0;
            foreach (var l in lights) if (l != null && l.enabled) lit++;
            RenderSettings.ambientLight = Color.Lerp(ambient * 0.25f, ambient, lit / (float)total);

            // The dark has caught up with him: the whispers close in and his nerve goes.
            bool caught = darkRadius < pd;
            AudioManager.SetAmbienceVolume("whispers", caught ? 0.95f : 0.55f, 0.4f);
            if (caught) StoryStateManager.Instance?.ChangeComposure(-6f * Time.deltaTime);

            glitchTimer -= Time.deltaTime;
            if (glitchTimer <= 0f) { AudioManager.PlayRandom("glitch", 4, 0.35f); glitchTimer = UnityEngine.Random.Range(1.2f, 3f); }

            // 5 -- through the door.
            if (doorPoint != null && Vector3.Dot(pos - doorPoint.position, intoBedroom.normalized) > 0.45f) break;
            yield return null;
        }

        StoryStateManager.Set("reachedDoor");
        PlayerControl.Lock(this);
        if (p != null) p.canRun = false;
        if (door != null) door.Close(0.16f);
        yield return new WaitForSeconds(0.12f);
        AudioManager.Play("door_slam", 1f);
        AudioManager.StopAllAmbience(0.05f);
        SetAll(false);
        ScreenFader.Set(1f);
        yield return new WaitForSeconds(2.0f);

        RenderSettings.ambientLight = ambient;
        // The dream is over: lights back to how they were, the writing gone.
        foreach (var d in decals) if (d != null) Destroy(d);
        decals.Clear();
        for (int i = 0; i < lights.Count; i++) if (lights[i] != null) { lights[i].intensity = baseIntensity[i]; lights[i].enabled = true; }
        PlayerControl.Unlock(this);
        Running = false;
        OnEscaped?.Invoke();
    }

    bool IsExtra(Light l) => extraLights != null && Array.IndexOf(extraLights, l) >= 0;

    float Dist(Vector3 p) => doorPoint != null ? Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(doorPoint.position.x, 0, doorPoint.position.z)) : 0f;

    void SetAll(bool on)
    {
        foreach (var l in lights) if (l != null) l.enabled = on;
    }

    // A lamp doesn't just switch off in a nightmare: it stutters, then dies with a click.
    IEnumerator Die(Light l)
    {
        Vector3 at = l.transform.position;
        float baseI = l.intensity;
        l.enabled = false;                 // claimed: the chase loop won't start a second Die on it
        for (int i = 0; i < 3; i++)
        {
            l.enabled = true; l.intensity = baseI * UnityEngine.Random.Range(0.2f, 1f);
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.03f, 0.08f));
            l.enabled = false;
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.03f, 0.09f));
        }
        l.intensity = baseI;
        l.enabled = false;
        AudioManager.PlayAt("light_switch", at, 0.7f, 1f, 12f, 0.7f);
    }

    // Chapter three opens with the word already dried on the walls, fewer and darker.
    public void SpawnWritingNow(int count)
    {
        int keep = decalCount;
        decalCount = count;
        SpawnWriting();
        decalCount = keep;
    }

    public void ClearWriting()
    {
        foreach (var d in decals) if (d != null) Destroy(d);
        decals.Clear();
    }

    // Writes ПРОСЫПАЙСЯ across the walls.
    //
    // The walls' box colliders are only rough blockers -- thicker than the painted surface,
    // and solid across windows and doorways -- so the word must never be placed against
    // them. Instead every wall mesh gets a temporary, exact mesh collider on a layer of its
    // own; rays fired from inside the hall land on the real painted surface, and a decal is
    // kept only if all four of its corners also land flat on that same surface (so nothing
    // hangs over a window, a doorway, a corner or a frame). The temporary colliders are
    // removed again straight after.
    const int SurfaceLayer = 31;

    void SpawnWriting()
    {
        if (wakeUpMaterial == null || floorsRoot == null || wallsRoot == null) return;
        Bounds area = new Bounds(floorsRoot.position, Vector3.zero);
        foreach (var c in floorsRoot.GetComponentsInChildren<Collider>()) area.Encapsulate(c.bounds);

        var temp = new List<GameObject>();
        foreach (var mf in wallsRoot.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var go = new GameObject("WallSurface");
            go.layer = SurfaceLayer;
            go.transform.SetParent(mf.transform, false);
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            temp.Add(go);
        }
        Physics.SyncTransforms();
        int mask = 1 << SurfaceLayer;

        int placed = 0, attempts = 0;
        while (placed < decalCount && attempts < decalCount * 25)
        {
            attempts++;
            Vector3 origin = new Vector3(UnityEngine.Random.Range(area.min.x, area.max.x), UnityEngine.Random.Range(0.8f, 2.3f), UnityEngine.Random.Range(area.min.z, area.max.z));
            Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, 7f, mask, QueryTriggerInteraction.Ignore)) continue;
            if (Mathf.Abs(hit.normal.y) > 0.15f || Vector3.Dot(hit.normal, -dir) < 0.35f) continue;   // the inside face, not an edge

            float w = UnityEngine.Random.Range(decalWidth.x, decalWidth.y);
            float h = w / decalAspect;
            Quaternion rot = Quaternion.LookRotation(-hit.normal, Vector3.up) * Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-10f, 10f));
            if (!FlatUnder(hit.point, hit.normal, rot, w, h, mask)) continue;

            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Prosypaisya";
            q.layer = ColorKeepLayer;
            q.transform.SetParent(dreamRoot, true);
            q.transform.position = hit.point + hit.normal * (0.004f + (placed % 6) * 0.0015f);
            q.transform.rotation = rot;
            q.transform.localScale = new Vector3(w, h, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = wakeUpMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            decals.Add(q);
            placed++;
        }
        foreach (var t in temp) Destroy(t);
    }

    // All four corners of the word must sit on the same flat stretch of wall.
    static bool FlatUnder(Vector3 point, Vector3 normal, Quaternion rot, float w, float h, int mask)
    {
        Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
        foreach (var c in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f) })
        {
            Vector3 corner = point + right * (c.x * w) + up * (c.y * h);
            if (!Physics.Raycast(corner + normal * 0.15f, -normal, out RaycastHit hc, 0.3f, mask, QueryTriggerInteraction.Ignore)) return false;
            if (Vector3.Dot(hc.normal, normal) < 0.98f || Mathf.Abs(hc.distance - 0.15f) > 0.02f) return false;
        }
        return true;
    }
}
