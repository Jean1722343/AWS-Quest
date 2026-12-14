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

    void LateUpdate()
    {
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
    Transform body, legL, legR;
    System.Random rng;

    public static Villager Create(Vector2 home, Color shirt, int seed)
    {
        var go = new GameObject("Aldeano");
        var v = go.AddComponent<Villager>();
        v.home = home;
        v.rng = new System.Random(seed);
        go.transform.position = World.Ground(home + new Vector2((float)v.rng.NextDouble() * 12f - 6f, (float)v.rng.NextDouble() * 12f - 6f));
        v.body = Geo.Pivot(go.transform, "Body", new Vector3(0, 0.45f, 0));
        Geo.Caps(v.body, new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.55f, 0.6f), Mat.Character(shirt, 0.02f));
        Geo.Ball(v.body, new Vector3(0, 1.35f, 0), Vector3.one * 0.6f, Mat.Character(new Color(1f, 0.86f, 0.72f), 0.02f));
        Geo.Ball(v.body, new Vector3(0, 1.55f, -0.05f), new Vector3(0.62f, 0.35f, 0.62f), Mat.Character(new Color(0.35f, 0.22f, 0.12f), 0.015f));
        for (int s = -1; s <= 1; s += 2)
            Geo.Ball(v.body, new Vector3(s * 0.12f, 1.38f, 0.26f), new Vector3(0.09f, 0.11f, 0.05f), Mat.Character(Color.black, 0f));
        v.legL = Geo.Pivot(go.transform, "LegL", new Vector3(-0.15f, 0.45f, 0));
        v.legR = Geo.Pivot(go.transform, "LegR", new Vector3(0.15f, 0.45f, 0));
        foreach (var l in new[] { v.legL, v.legR }) Geo.Caps(l, new Vector3(0, -0.22f, 0), new Vector3(0.2f, 0.25f, 0.2f), Mat.Character(new Color(0.3f, 0.3f, 0.4f), 0.015f));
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
            legL.localRotation = legR.localRotation = Quaternion.identity;
            body.localPosition = new Vector3(0, 0.45f, 0);
            return;
        }
        Vector3 step = d.normalized * 2.2f * dt;
        Vector3 np = transform.position + step;
        np.y = World.Height(np.x, np.z);
        transform.position = np;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 6f);
        phase += dt * 9f;
        float s = Mathf.Sin(phase);
        legL.localRotation = Quaternion.Euler(s * 35f, 0, 0);
        legR.localRotation = Quaternion.Euler(-s * 35f, 0, 0);
        body.localPosition = new Vector3(0, 0.45f + Mathf.Abs(s) * 0.06f, 0);
    }
}
