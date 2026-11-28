using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

// Plays a pre-rendered cutscene full screen -- the first dream is a POV film rendered in
// Blender, with its sound baked into the clip. The player can always skip by holding
// Space or Esc for a moment (a hold, so a stray press can't throw the scene away), and
// the caller's onFinished runs either way so the story never stalls on a skipped film.
public class CutscenePlayer : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    private static CutscenePlayer instance;
    private VideoPlayer player;
    private RenderTexture target;
    private float holdTime;
    private const float HoldToSkip = 1.0f;

    void Awake() { instance = this; }

    public static Coroutine Play(VideoClip clip, Action onFinished = null)
    {
        return instance.StartCoroutine(instance.PlayRoutine(clip, onFinished));
    }

    IEnumerator PlayRoutine(VideoClip clip, Action onFinished)
    {
        if (clip == null) { onFinished?.Invoke(); yield break; }
        IsPlaying = true;
        PlayerControl.Lock(this);

        if (target == null) target = new RenderTexture(1920, 1080, 0);
        if (player == null)
        {
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
        }
        player.targetTexture = target;
        player.clip = clip;
        player.isLooping = false;
        player.Prepare();
        while (!player.isPrepared) yield return null;

        AudioManager.StopAllAmbience(0.5f);
        player.Play();
        holdTime = 0f;
        bool skipped = false;
        // Wait for the clip to start, then until it ends or is skipped.
        while (!player.isPlaying) yield return null;
        while (player.isPlaying)
        {
            var k = Keyboard.current;
            bool holding = k != null && (k.spaceKey.isPressed || k.escapeKey.isPressed);
            holdTime = holding ? holdTime + Time.unscaledDeltaTime : Mathf.Max(0f, holdTime - Time.unscaledDeltaTime * 2f);
            if (holdTime >= HoldToSkip) { skipped = true; break; }
            yield return null;
        }
        player.Stop();
        if (skipped) AudioManager.Play("ui_back", 0.4f);
        ScreenFader.Set(1f);
        IsPlaying = false;
        PlayerControl.Unlock(this);
        onFinished?.Invoke();
    }

    void OnGUI()
    {
        if (!IsPlaying || target == null) return;
        GUI.depth = -1050;
        UIStyle.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), target, ScaleMode.ScaleToFit);

        float u = UIStyle.U;
        float a = holdTime > 0f ? 0.9f : 0.28f;
        string label = holdTime > 0f ? "Keep holding to skip" : "Hold Space to skip";
        var st = UIStyle.Text(Mathf.RoundToInt(14 * u), new Color(UIStyle.Bone.r, UIStyle.Bone.g, UIStyle.Bone.b, a), TextAnchor.LowerRight);
        GUI.Label(new Rect(Screen.width - 330 * u, Screen.height - 46 * u, 300 * u, 22 * u), label, st);
        if (holdTime > 0f)
            UIStyle.Fill(new Rect(Screen.width - 230 * u, Screen.height - 20 * u, 200 * u * Mathf.Clamp01(holdTime / HoldToSkip), 1), UIStyle.Bone);
    }
}
