using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The instance shares an epoch and a starting season, not the animation frames.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class SeasonClock : UdonSharpBehaviour
{
    public int secondsPerSeason = 180;
    public Transform hand;
    public Transform crown;
    public Transform[] gears;
    public Transform[] seals;
    public Renderer[] seasonalMeshes;
    public AudioSource mechanism;
    public AudioSource music;
    public AudioSource bell;
    public Transform paper;
    public Transform clapper;

    [UdonSynced] private bool initialized;
    [UdonSynced] private bool paused;
    [UdonSynced] private int startSeason;
    [UdonSynced] private int epoch;

    private int current = -1;
    private bool ready;
    private Material[] paints;
    private Quaternion tilt;
    private Vector3[] rest;
    private float startAngle;
    private float angle;
    private float destination;
    private Vector4 weights;
    private Vector4 from;
    private Vector4 target;
    private float transition = -10f;
    private float nextCheck;
    private float windAt = -10f;
    private float bellAt = -10f;
    private Quaternion paperRest;
    private Quaternion clapperRest;
    private bool lastPause;

    // Each client observes feet locally. No network event per step.
    private Material pool;
    private VRCPlayerApi[] visitors;
    private int[] wading;
    private Vector3[] lastStep;
    private float[] lastSplash;
    private float sampleAt;
    private int rippleSlot;
    private float rippleEnd;

    private void Start()
    {
        tilt = hand.localRotation;
        rest = new Vector3[4];
        for (int i = 0; i < 4; i++) rest[i] = seals[i].localPosition;
        paints = new Material[seasonalMeshes.Length];
        for (int i = 0; i < paints.Length; i++)
        {
            paints[i] = seasonalMeshes[i].material;
            if (paints[i].HasProperty("_RippleTime")) pool = paints[i];
        }
        AllocateVisitors(16);
        paperRest = paper.localRotation;
        clapperRest = clapper.localRotation;
        ready = true;
        if (!initialized && Networking.IsOwner(gameObject))
        {
            initialized = true;
            epoch = Networking.GetServerTimeInMilliseconds();
            RequestSerialization();
        }
        RefreshClock();
    }

    private int SeasonNow()
    {
        if (paused || !initialized) return startSeason;
        // Subtract as signed milliseconds first so a server clock wrap is harmless.
        int elapsed = Networking.GetServerTimeInMilliseconds() - epoch;
        return (startSeason + Mathf.Max(0, elapsed) / (1000 * secondsPerSeason)) % 4;
    }

    public void Choose(int index)
    {
        if (!ready) return;
        if (index == 5)
        {
            bellAt = Time.time;
            bell.Play();
            music.mute = !music.mute;
            return;
        }
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        if (!Networking.IsOwner(gameObject)) return;
        startSeason = index < 4 ? index : SeasonNow();
        if (index == 4) paused = !paused;
        initialized = true;
        epoch = Networking.GetServerTimeInMilliseconds();
        RequestSerialization();
        RefreshClock();
    }

    public override void OnDeserialization()
    {
        if (ready) RefreshClock();
    }

    private void RefreshClock()
    {
        if (!initialized) return;
        int n = SeasonNow();
        if (lastPause != paused)
        {
            lastPause = paused;
            if (current >= 0) { windAt = Time.time; mechanism.Play(); }
        }
        if (n == current) return;
        target = new Vector4(n == 0 ? 1 : 0, n == 1 ? 1 : 0, n == 2 ? 1 : 0, n == 3 ? 1 : 0);
        if (current < 0)
        {
            Paint(target);
            Pose(n * 90f);
        }
        else
        {
            startAngle = angle;
            destination = angle + Mathf.Repeat(n * 90f - angle, 360f);
            from = weights;
            transition = Time.time;
            mechanism.Play();
        }
        current = n;
    }

    private void Paint(Vector4 value)
    {
        weights = value;
        for (int i = 0; i < paints.Length; i++) paints[i].SetVector("_Seasons", value);
    }

    private void Pose(float degrees)
    {
        angle = degrees;
        hand.localRotation = tilt * Quaternion.Euler(0f, degrees, 0f);
        for (int i = 0; i < gears.Length; i++)
            gears[i].localRotation = tilt * Quaternion.Euler(0f, degrees * (i % 2 == 0 ? 3f : -7f / 3f), 0f);
    }

    private void AllocateVisitors(int capacity)
    {
        visitors = new VRCPlayerApi[capacity];
        wading = new int[capacity];
        lastStep = new Vector3[capacity];
        lastSplash = new float[capacity];
    }

    private void SamplePools(float now)
    {
        int count = VRCPlayerApi.GetPlayerCount();
        if (count > visitors.Length) AllocateVisitors(count + 8);
        visitors = VRCPlayerApi.GetPlayers(visitors);
        for (int i = 0; i < count; i++)
        {
            VRCPlayerApi visitor = visitors[i];
            if (!Utilities.IsValid(visitor)) continue;
            Vector3 p = visitor.GetPosition();
            float x = Mathf.Abs(p.x);
            // A few centimetres of tolerance at the -0.17 m waterline for foot offsets.
            if (p.y > -.135f || p.y < -.5f || x < 1.94f || x > 9.9f || p.z < 2.4f || p.z > 14.5f)
            {
                wading[i] = 0;
                continue;
            }
            int id = visitor.playerId + 1;
            bool entering = wading[i] != id;
            bool moving = (p - lastStep[i]).sqrMagnitude >= .09f;
            if (!entering && now - lastSplash[i] < (moving ? .29f : 1.6f)) continue;
            wading[i] = id;
            lastStep[i] = p;
            lastSplash[i] = now;
            float strength = entering ? 1f : (moving ? .76f : .23f);
            pool.SetVector("_Ripple" + rippleSlot, new Vector4(p.x, p.z, now, strength));
            rippleSlot = (rippleSlot + 1) % 12;
            rippleEnd = now + 2.4f;
        }
    }

    private void Update()
    {
        float now = Time.time;
        if (pool != null)
        {
            if (now >= sampleAt)
            {
                sampleAt = now + .10f;
                SamplePools(now);
            }
            if (rippleEnd > 0f)
            {
                pool.SetFloat("_RippleTime", now);
                if (now >= rippleEnd) rippleEnd = 0f;
            }
        }
        if (now >= nextCheck)
        {
            nextCheck = now + .5f;
            RefreshClock();
        }
        if (transition >= 0f)
        {
            float t = now - transition;
            float a = Mathf.SmoothStep(0f, 1f, t / 2.2f);
            Pose(Mathf.Lerp(startAngle, destination, a));
            Paint(Vector4.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / 3.6f)));
            float press = .006f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .45f));
            for (int i = 0; i < 4; i++)
                seals[i].localPosition = i == current ? rest[i] - tilt * Vector3.up * press : rest[i];
            if (t >= 3.6f) transition = -10f;
        }
        if (windAt >= 0f)
        {
            float t = Mathf.Clamp01((now - windAt) * 1.5f);
            crown.localRotation = tilt * Quaternion.Euler(360f * Mathf.SmoothStep(0f, 1f, t), 0f, 0f);
            if (t >= 1f) windAt = -10f;
        }
        if (bellAt >= 0f)
        {
            float t = now - bellAt;
            float swing = Mathf.Sin(t * 12f) * Mathf.Max(0f, 1f - t / 2f);
            paper.localRotation = paperRest * Quaternion.Euler(0f, 0f, 23f * swing);
            clapper.localRotation = clapperRest * Quaternion.Euler(0f, 0f, 10f * swing);
            if (t >= 2f) bellAt = -10f;
        }
    }
}
