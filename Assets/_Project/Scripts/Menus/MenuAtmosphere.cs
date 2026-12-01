using System.Collections;
using UnityEngine;

/// <summary>
/// Ambiente de la portada: murciélagos que vuelan y aletean alrededor de la luna y del castillo,
/// y rayos que caen cada pocos segundos iluminando la escena.
/// </summary>
public class MenuAtmosphere : MonoBehaviour
{
    [Header("Murciélagos")]
    [SerializeField] private Transform[] bats;
    [Tooltip("Centro de la bandada grande (la luna)")]
    [SerializeField] private Vector3 moonFlockCenter = new Vector3(5f, 3f, 5f);
    [Tooltip("Centro de la bandada pequeña (sobre el castillo)")]
    [SerializeField] private Vector3 castleFlockCenter = new Vector3(-5f, 3f, 2f);
    [SerializeField] private float flapSpeed = 14f;
    [SerializeField] private float flapAngle = 38f;

    [Header("Rayo")]
    [SerializeField] private LineRenderer bolt;
    [SerializeField] private LineRenderer boltGlow;
    [SerializeField] private LineRenderer branch;
    [SerializeField] private Light flash;
    [SerializeField] private Vector3 boltTop = new Vector3(-4.8f, 5.6f, 4f);
    [SerializeField] private Vector3 boltBottom = new Vector3(-5.2f, -0.5f, 4f);
    [SerializeField] private Vector2 boltInterval = new Vector2(3.5f, 8f);
    [SerializeField] private float flashIntensity = 6f;

    private struct Orbit { public Vector3 center; public Vector2 radius; public float speed, phase; }
    private Orbit[] orbits;
    private Transform[] leftWings, rightWings;
    private Vector3[] lastPos;

    private void Awake()
    {
        int n = bats != null ? bats.Length : 0;
        orbits = new Orbit[n];
        leftWings = new Transform[n];
        rightWings = new Transform[n];
        lastPos = new Vector3[n];
        var rng = new System.Random(42);

        for (int i = 0; i < n; i++)
        {
            bool nearMoon = i < n * 0.65f;
            orbits[i] = new Orbit
            {
                center = (nearMoon ? moonFlockCenter : castleFlockCenter) + new Vector3(0f, 0f, -1f - i * 0.05f),
                radius = new Vector2(1.1f + (float)rng.NextDouble() * (nearMoon ? 2.2f : 1.6f), 0.5f + (float)rng.NextDouble() * 0.9f),
                speed = (0.35f + (float)rng.NextDouble() * 0.4f) * (rng.Next(2) == 0 ? 1f : -1f),
                phase = (float)rng.NextDouble() * Mathf.PI * 2f,
            };
            if (bats[i] == null) continue;
            leftWings[i] = bats[i].Find("AlaIzq");
            rightWings[i] = bats[i].Find("AlaDer");
            lastPos[i] = bats[i].position;
        }

        SetBolt(false, 0f);
    }

    private void Start()
    {
        if (bolt != null) StartCoroutine(LightningLoop());
    }

    private void Update()
    {
        if (bats == null) return;
        float t = Time.time;

        for (int i = 0; i < bats.Length; i++)
        {
            Transform b = bats[i];
            if (b == null) continue;
            Orbit o = orbits[i];

            float a = o.phase + t * o.speed;
            Vector3 p = o.center + new Vector3(Mathf.Cos(a) * o.radius.x,
                                               Mathf.Sin(a * 2f) * o.radius.y * 0.5f + Mathf.Sin(t * 1.7f + o.phase) * 0.12f, 0f);
            // Se inclina un poco hacia donde vuela
            float dx = p.x - lastPos[i].x;
            b.position = p;
            b.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-dx * 400f, -15f, 15f));
            lastPos[i] = p;

            float flap = Mathf.Sin(t * flapSpeed + o.phase * 3f) * flapAngle;
            if (rightWings[i] != null) rightWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            if (leftWings[i] != null) leftWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }

    // ---------------- Rayos ----------------

    private IEnumerator LightningLoop()
    {
        yield return new WaitForSeconds(1.2f);
        while (true)
        {
            GenerateBolt();

            SetBolt(true, 1f);   Flash(1f);    yield return new WaitForSeconds(0.07f);
            SetBolt(false, 0f);  Flash(0.25f); yield return new WaitForSeconds(0.06f);
            SetBolt(true, 1f);   Flash(0.85f); yield return new WaitForSeconds(0.14f);

            float fade = 0.3f, k = 0f;
            while (k < fade)
            {
                k += Time.deltaTime;
                float a = 1f - k / fade;
                SetBolt(true, a);
                Flash(0.85f * a);
                yield return null;
            }
            SetBolt(false, 0f);
            Flash(0f);

            yield return new WaitForSeconds(Random.Range(boltInterval.x, boltInterval.y));
        }
    }

    /// <summary>Rayo en zigzag (cada vez distinto) y una rama que sale hacia un lado.</summary>
    private void GenerateBolt()
    {
        const int segments = 14;
        var pts = new Vector3[segments + 1];
        float drift = 0f;
        for (int i = 0; i <= segments; i++)
        {
            float f = i / (float)segments;
            Vector3 p = Vector3.Lerp(boltTop, boltBottom, f);
            if (i > 0 && i < segments)
            {
                drift = Mathf.Clamp(drift + Random.Range(-0.38f, 0.38f), -0.7f, 0.7f);
                p.x += drift;
            }
            pts[i] = p;
        }
        Apply(bolt, pts);
        Apply(boltGlow, pts);

        if (branch != null)
        {
            int from = Random.Range(4, 8);
            float dir = Random.value < 0.5f ? -1f : 1f;
            var b = new Vector3[6];
            b[0] = pts[from];
            for (int i = 1; i < b.Length; i++)
                b[i] = b[i - 1] + new Vector3(dir * Random.Range(0.18f, 0.4f), -Random.Range(0.25f, 0.45f), 0f);
            Apply(branch, b);
        }
    }

    private static void Apply(LineRenderer lr, Vector3[] pts)
    {
        if (lr == null) return;
        lr.positionCount = pts.Length;
        lr.SetPositions(pts);
    }

    private void SetBolt(bool on, float alpha)
    {
        foreach (LineRenderer lr in new[] { bolt, boltGlow, branch })
        {
            if (lr == null) continue;
            lr.enabled = on;
            Color s = lr.startColor, e = lr.endColor;
            s.a = alpha * (lr == boltGlow ? 0.35f : 1f);
            e.a = alpha * (lr == boltGlow ? 0.2f : 0.9f);
            lr.startColor = s;
            lr.endColor = e;
        }
    }

    private void Flash(float amount)
    {
        if (flash != null) flash.intensity = flashIntensity * amount;
    }
}
