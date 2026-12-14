using System.Collections.Generic;
using UnityEngine;

/// <summary>Vida en el mundo: aldeanos que pasean, luciérnagas y polen alrededor de Cody, e indicador del objetivo fijado.</summary>
public class Ambience : MonoBehaviour
{
    ParticleSystem motes;
    Transform targetRing;
    readonly List<Villager> villagers = new List<Villager>();

    public static Ambience Create()
    {
        var go = new GameObject("Ambiente");
        var a = go.AddComponent<Ambience>();
        a.Build();
        return a;
    }

    void Build()
    {
        // Partículas flotantes (polen de día, chispas en la fortaleza) que siguen a la cámara
        var go = new GameObject("Polen");
        go.transform.SetParent(transform, false);
        motes = go.AddComponent<ParticleSystem>();
        motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = motes.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = new Color(1f, 0.95f, 0.7f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        main.gravityModifier = -0.01f;
        var emission = motes.emission;
        emission.rateOverTime = 26f;
        var shape = motes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 8f, 40f);
        var col = motes.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var noise = motes.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.3f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat.FX(Color.white);
        motes.Play();
        BuildQuestMarker();

        // Anillo bajo el enemigo fijado (al que van los ataques a distancia y los hechizos)
        var ring = Geo.Mesh(Geo.FlatQuad, transform, "Objetivo", Vector3.zero, Vector3.one * 2.6f, Mat.DecalInstance(new Color(1f, 0.75f, 0.2f, 0.9f), Mat.Ring));
        ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.AddComponent<Spinner>().speed = new Vector3(0, 90, 0);
        targetRing = ring.transform;
        targetRing.gameObject.SetActive(false);

        // Aldeanos que pasean por los pueblos
        var rng = new System.Random(3);
        Vector2[] villages = { new Vector2(0, -100), new Vector2(-102, -42), new Vector2(54, -20), new Vector2(-80, 78), new Vector2(96, 102) };
        Color[] shirts = { new Color(0.8f, 0.3f, 0.3f), new Color(0.3f, 0.5f, 0.85f), new Color(0.9f, 0.75f, 0.3f), new Color(0.45f, 0.7f, 0.4f), new Color(0.7f, 0.45f, 0.8f) };
        foreach (var v in villages)
            for (int i = 0; i < 3; i++)
                villagers.Add(Villager.Create(v, shirts[rng.Next(shirts.Length)], rng.Next()));
    }

    Transform beacon, beaconGem, arrow;
    Material arrowMat;

    void BuildQuestMarker()
    {
        beacon = new GameObject("Baliza de misión").transform;
        beacon.SetParent(transform, false);
        var beam = Geo.Mesh(Geo.Primitive(PrimitiveType.Cylinder), beacon, "Haz", new Vector3(0, 25f, 0), new Vector3(1.6f, 25f, 1.6f),
                            Mat.FXInstance(new Color(1f, 0.8f, 0.3f, 0.35f), Mat.Solid));
        beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beaconGem = new GameObject("Gema").transform;
        beaconGem.SetParent(beacon, false);
        Geo.PyramidObj(beaconGem, new Vector3(0, 0, 0), new Vector3(1.6f, 1.4f, 1.6f), Mat.Toon(new Color(1f, 0.85f, 0.3f), 0, new Color(0.8f, 0.5f, 0f)));
        Geo.PyramidObj(beaconGem, new Vector3(0, 0, 0), new Vector3(1.6f, 1.4f, 1.6f), Mat.Toon(new Color(1f, 0.85f, 0.3f), 0, new Color(0.8f, 0.5f, 0f)), new Vector3(180, 0, 0));
        VFX.Glow(beaconGem, new Color(1f, 0.8f, 0.3f, 0.8f), 5f);
        beaconGem.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 120, 0);
        arrowMat = Mat.DecalInstance(new Color(1f, 0.82f, 0.25f, 0.95f), Icons.Get("arrow").texture);
        var a = Geo.Mesh(Geo.FlatQuad, transform, "Flecha", Vector3.zero, Vector3.one * 1.8f, arrowMat);
        a.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arrow = a.transform;
    }

    void UpdateQuestMarker()
    {
        var g = Game.I;
        if (g == null || g.player == null || beacon == null) return;
        Vector3 target = World.Ground(g.Quest.target);
        Vector3 p = g.player.transform.position;
        Vector3 d = target - p;
        d.y = 0;
        float dist = d.magnitude;
        bool done = g.Quest.kind == QuestKind.Done;
        beacon.gameObject.SetActive(!done && dist > 9f);
        beacon.position = target;
        beaconGem.localPosition = new Vector3(0, 6f + Mathf.Sin(Time.time * 2f) * 0.6f, 0);
        arrow.gameObject.SetActive(!done && dist > 6f && !g.Paused);
        if (dist > 0.1f)
        {
            Vector3 dir = d / dist;
            Vector3 pos = p + dir * 2.4f;
            arrow.position = new Vector3(pos.x, World.Height(pos.x, pos.z) + 0.18f, pos.z);
            arrow.rotation = Quaternion.LookRotation(dir);
            var c = arrowMat.GetColor("_Color");
            c.a = 0.55f + Mathf.Sin(Time.time * 4f) * 0.35f;
            arrowMat.SetColor("_Color", c);
        }
    }

    void LateUpdate()
    {
        UpdateQuestMarker();
        var cam = CameraRig.Cam;
        if (cam != null)
        {
            motes.transform.position = cam.transform.position + cam.transform.forward * 12f;
            var main = motes.main;
            bool fortress = Game.I != null && World.RegionAt(Game.I.player.transform.position) == 5;
            main.startColor = fortress ? new Color(1f, 0.35f, 0.2f, 0.9f) : new Color(1f, 0.95f, 0.7f, 0.8f);
        }
        var p = Player.I;
        Unit target = p != null && p.Alive ? Unit.Nearest(p.transform.position, 22f) : null;
        targetRing.gameObject.SetActive(target != null);
        if (target != null)
        {
            Vector3 pos = target.transform.position;
            targetRing.position = new Vector3(pos.x, World.Height(pos.x, pos.z) + 0.15f, pos.z);
            targetRing.localScale = Vector3.one * (target.radius * 2.6f + 0.6f);
        }
    }
}

/// <summary>Aldeano decorativo que camina entre puntos de su pueblo.</summary>
public class Villager : MonoBehaviour
{
    Vector2 home;
    Vector3 target;
    float wait, phase;
    Transform body;
    Props.Rig person;
    System.Random rng;

    public static Villager Create(Vector2 home, Color shirt, int seed)
    {
        var go = new GameObject("Aldeano");
        var v = go.AddComponent<Villager>();
        v.home = home;
        v.rng = new System.Random(seed);
        go.transform.position = World.Ground(home + new Vector2((float)v.rng.NextDouble() * 12f - 6f, (float)v.rng.NextDouble() * 12f - 6f));
        v.body = Geo.Pivot(go.transform, "Body", Vector3.zero);
        v.person = Folk.Build(v.body, seed, shirt, 2.1f + (float)v.rng.NextDouble() * 0.3f, v.rng.NextDouble() < 0.3 ? 0 : -1);
        if (v.person == null)
        {
            Geo.Caps(v.body, new Vector3(0, 1f, 0), new Vector3(0.7f, 0.55f, 0.6f), Mat.Character(shirt, 0.02f));
            Geo.Ball(v.body, new Vector3(0, 1.8f, 0), Vector3.one * 0.6f, Mat.Character(new Color(1f, 0.86f, 0.72f), 0.02f));
        }
        v.target = go.transform.position;
        return v;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 d = target - transform.position;
        d.y = 0;
        if (d.magnitude < 0.4f)
        {
            wait -= dt;
            if (wait <= 0f)
            {
                wait = 1.5f + (float)rng.NextDouble() * 3f;
                var o = new Vector2((float)rng.NextDouble() * 22f - 11f, (float)rng.NextDouble() * 22f - 11f);
                target = World.Ground(home + o);
                if (World.Blocked(target + Vector3.up, 0.8f)) target = transform.position;
            }
            if (person != null) person.Idle(Time.time + phase);
            body.localPosition = Vector3.zero;
            return;
        }
        Vector3 step = d.normalized * 2.2f * dt;
        Vector3 np = transform.position + step;
        np.y = World.Height(np.x, np.z);
        transform.position = np;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 6f);
        phase += dt * 9f;
        if (person != null) person.Walk(phase, 1f);
        body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(phase)) * 0.06f, 0);
    }
}
