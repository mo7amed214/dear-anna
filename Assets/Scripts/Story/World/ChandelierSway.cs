using UnityEngine;

// "Above him, the chandelier is swaying left and right, left and right."
// Swings the chandelier like a pendulum from its ceiling mount. Its light swings with it,
// so the shadows in the room slide back and forth -- the first thing Stanislav sees each
// time he wakes. Amplitude can be eased to zero (the very end of the story) with Settle().
public class ChandelierSway : MonoBehaviour
{
    public float amplitude = 7f;          // degrees either side
    public float period = 4.2f;           // seconds for a full left-right-left
    public Vector3 axis = Vector3.forward;
    public bool creak = true;

    private Vector3 basePos;
    private Quaternion baseRot;
    private Vector3 pivot;
    private float phase, targetAmplitude, lastSide;

    void Awake()
    {
        basePos = transform.position;
        baseRot = transform.rotation;
        // The pivot is the top of everything the chandelier draws: where it hangs from.
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            pivot = new Vector3(b.center.x, b.max.y, b.center.z);
        }
        else pivot = basePos + Vector3.up * 0.5f;
        targetAmplitude = amplitude;
    }

    public void Settle(float seconds) { targetAmplitude = 0f; settleRate = amplitude / Mathf.Max(0.1f, seconds); }
    public void Swing(float newAmplitude) { targetAmplitude = newAmplitude; settleRate = 3f; }
    private float settleRate = 3f;

    void Update()
    {
        amplitude = Mathf.MoveTowards(amplitude, targetAmplitude, settleRate * Time.deltaTime);
        phase += Time.deltaTime * Mathf.PI * 2f / period;
        float s = Mathf.Sin(phase);
        float angle = amplitude * s;
        transform.SetPositionAndRotation(basePos, baseRot);
        transform.RotateAround(pivot, axis, angle);

        // A faint creak of the chain at each end of the swing.
        float side = Mathf.Sign(Mathf.Cos(phase));
        if (creak && amplitude > 2f && side != lastSide && Random.value < 0.35f)
            AudioManager.PlayAt("creak_" + Random.Range(0, 3), pivot, 0.18f, 1f, 7f, Random.Range(0.85f, 1.1f));
        lastSide = side;
    }
}
