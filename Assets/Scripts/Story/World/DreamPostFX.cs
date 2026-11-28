using UnityEngine;
using UnityEngine.Rendering;

// The dream's own lens: a global post-processing volume (chromatic fringing, a slight
// barrel distortion, heavier grain, a closer vignette) whose weight follows
// GameState.IsDreaming. Waking life keeps the clean grey; the moment he crosses into a
// dream the picture loosens at its edges, and it tightens again when he wakes.
[RequireComponent(typeof(Volume))]
public class DreamPostFX : MonoBehaviour
{
    public float fadeSeconds = 2.5f;
    private Volume volume;

    void Awake()
    {
        volume = GetComponent<Volume>();
        volume.weight = GameState.IsDreaming ? 1f : 0f;
    }

    void Update()
    {
        float target = GameState.IsDreaming ? 1f : 0f;
        volume.weight = Mathf.MoveTowards(volume.weight, target, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
    }
}
