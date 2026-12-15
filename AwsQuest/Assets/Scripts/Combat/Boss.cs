using System.Collections.Generic;
using UnityEngine;

/// <summary>Jefes: modelo propio, patrones de ataque telegrafiados y fases (Lord Downtime tiene tres).</summary>
public class Boss : Unit
{
    public BossDef def;
    public int phase = 1;
    public bool engaged;

    enum Pattern { Slam, Shockwave, Barrage, Charge, Summon, Rain, Teleport, Cleave, Leap }

    Transform model;
    readonly List<Transform> animated = new List<Transform>();
    Vector3 arenaCenter;
    float attackTimer = 2.5f, speed = 3.2f, busy;
    bool charging, leaping;
    float rooted, stepTimer, strafeSign = 1f, baseSpeed;
    Vector3 baseScale;
    Vector3 chargeDir;
    float chargeTime;
    int summonCount;
    GameObject aura;
    float hoverBase;
    MonsterModel monster;

    public static Boss Create(BossDef def, int playerLevel)
    {
        var go = new GameObject(def.name);
        go.transform.position = World.Ground(def.arena) + new Vector3(0, 0, def.arenaRadius * 0.4f);
        var b = go.AddComponent<Boss>();
        b.def = def;
        b.Setup(playerLevel);
        return b;
    }

    void Setup(int playerLevel)
    {
        isBoss = true;
        displayName = def.name;
        level = playerLevel;
        maxHp = hp = def.hp * 2.1f * Game.PartyScale * Game.ThreatScale;          // dificultad aumentada (y por jugadores en la sala)
        damage = def.damage * 1.5f * Mathf.Sqrt(Game.PartyScale * Game.ThreatScale);
        baseMaxHp = maxHp;
        baseDamage = damage;
        arenaCenter = World.Ground(def.arena);
        model = Geo.Pivot(transform, "Model", Vector3.zero);
        switch (def.id)
        {
            case "golem":
                monster = MonsterModel.Spawn("Quaternius/Cute/Cyclops", model, 6.5f, def.color);
                if (monster == null) BuildGolem();
                else
                {
                    Geo.Label(model, "Datos huérfanos", new Vector3(0, 7.6f, 0), 0.14f, new Color(1f, 0.6f, 0.2f)).fontStyle = FontStyle.Bold;
                    VFX.Glow(model, new Color(1f, 0.55f, 0.1f, 0.35f), 8f, new Vector3(0, 3f, 0));
                }
                radius = 2.6f; break;
            case "hidra": BuildHydra(); radius = 2.8f; break;
            case "leviatan":
                monster = MonsterModel.Spawn("Quaternius/Cute/YellowDragon", model, 7f, def.color);
                if (monster == null) BuildLeviathan();
                else
                {
                    Geo.Label(model, "Full Scan", new Vector3(0, 8.2f, 0), 0.14f, new Color(0.5f, 0.85f, 1f)).fontStyle = FontStyle.Bold;
                    VFX.Glow(model, new Color(0.3f, 0.6f, 1f, 0.35f), 9f, new Vector3(0, 3.5f, 0));
                }
                radius = 3f; break;
            case "dragon":
                monster = MonsterModel.Spawn("Dragon", model, 9f, new Color(0.85f, 0.15f, 0.2f));
                if (monster == null) BuildDragon();
                else
                {
                    Geo.Label(model, "1M req/s", new Vector3(0, 10f, 0), 0.14f, new Color(1f, 0.4f, 0.3f)).fontStyle = FontStyle.Bold;
                    VFX.Glow(model, new Color(1f, 0.4f, 0.1f, 0.4f), 10f, new Vector3(0, 4f, 0));
                }
                radius = 3f; hoverBase = 2f; break;
            case "sombra":
                monster = MonsterModel.Spawn("Skeleton", model, 6.5f, new Color(0.45f, 0.2f, 0.75f));
                if (monster == null) BuildShadow();
                else
                {
                    aura = VFX.Glow(model, new Color(0.6f, 0.2f, 0.9f, 0.45f), 9f, new Vector3(0, 3f, 0));
                    Geo.Label(model, "root", new Vector3(0, 7.5f, 0), 0.14f, new Color(0.75f, 0.35f, 1f)).fontStyle = FontStyle.Bold;
                }
                radius = 1.8f; speed = 4.5f; break;
            default:
                // Caballero oscuro animado (Quaternius) con aura roja; si no está, el modelo propio
                monster = MonsterModel.Spawn("Quaternius/Bosses/Knight_Golden_Male", model, 7f, new Color(0.32f, 0.03f, 0.1f));
                if (monster == null) BuildLord();
                else
                {
                    aura = VFX.Glow(model, new Color(1f, 0.1f, 0.2f, 0.35f), 10f, new Vector3(0, 3.5f, 0));
                    Geo.Label(model, "503", new Vector3(0, 8.2f, 0), 0.16f, new Color(1f, 0.3f, 0.3f)).fontStyle = FontStyle.Bold;
                    for (int s = -1; s <= 1; s += 2)
                        Geo.ConeObj(model, new Vector3(s * 0.55f, 7.2f, 0), new Vector3(0.3f, 1.3f, 0.3f), M(new Color(0.95f, 0.75f, 0.25f)), new Vector3(0, 0, s * -30));
                }
                radius = 2.4f; speed = 5f; break;
        }
        var shadow = Geo.Mesh(Geo.FlatQuad, transform, "Sombra", new Vector3(0, 0.1f, 0), Vector3.one * radius * 3f,
                              Mat.DecalInstance(new Color(0, 0, 0, 0.4f), Mat.SoftDot));
        shadow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        AddBodyCollider(radius * 0.6f, radius * 2.2f);
        CacheRenderers();
        baseSpeed = speed;
        baseScale = transform.localScale;
        VFX.Pillar(transform.position, def.color + new Color(0.3f, 0.2f, 0.3f), 14f);
    }

    // ------------------------------------------------------------------ Modelos

    Material M(Color c, float outline = 0.04f, Color? e = null) { return Mat.Character(c, outline, e); }

    void Eyes(Transform parent, Vector3 pos, float spread, float size, Color c)
    {
        for (int s = -1; s <= 1; s += 2)
            Geo.Ball(parent, pos + new Vector3(s * spread, 0, 0), Vector3.one * size, M(c, 0f, c));
    }

    void BuildGolem()
    {
        Color stone = def.color, crack = new Color(1f, 0.55f, 0.1f);
        var body = Geo.Pivot(model, "Body", new Vector3(0, 3f, 0));
        Geo.Box(body, Vector3.zero, new Vector3(4f, 3.6f, 3f), M(stone), new Vector3(0, 0, 4));
        Geo.Box(body, new Vector3(0, 0.4f, 1.52f), new Vector3(2.4f, 0.25f, 0.05f), M(crack, 0f, crack));
        Geo.Box(body, new Vector3(-0.8f, -0.5f, 1.52f), new Vector3(0.25f, 1.4f, 0.05f), M(crack, 0f, crack), new Vector3(0, 0, 20));
        var head = Geo.Pivot(body, "Head", new Vector3(0, 2.5f, 0.3f));
        Geo.Box(head, Vector3.zero, new Vector3(2f, 1.5f, 1.8f), M(stone * 0.85f));
        Eyes(head, new Vector3(0, 0.1f, 0.92f), 0.45f, 0.35f, crack);
        // Archivos huérfanos pegados en el cuerpo
        for (int i = 0; i < 6; i++)
            Geo.Box(body, new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-1.4f, 1.6f), -1.5f), new Vector3(0.7f, 0.9f, 0.1f),
                    M(new Color(0.95f, 0.95f, 0.9f), 0.01f), new Vector3(0, 0, Random.Range(-30f, 30f)));
        for (int s = -1; s <= 1; s += 2)
        {
            var arm = Geo.Pivot(body, "Arm", new Vector3(s * 2.6f, 1f, 0));
            Geo.Box(arm, new Vector3(0, -1.4f, 0), new Vector3(1.4f, 3f, 1.4f), M(stone * 0.9f));
            Geo.Box(arm, new Vector3(0, -3.1f, 0.2f), new Vector3(1.8f, 1.2f, 1.8f), M(stone * 0.75f));
            animated.Add(arm);
            var leg = Geo.Pivot(model, "Leg", new Vector3(s * 1.1f, 1.3f, 0));
            Geo.Box(leg, new Vector3(0, -0.6f, 0), new Vector3(1.4f, 1.6f, 1.4f), M(stone * 0.8f));
        }
        Geo.Cyl(body, new Vector3(0, 1.9f, -0.6f), new Vector3(1.3f, 0.4f, 1.3f), M(Story.S3Color));
    }

    void BuildHydra()
    {
        // Cuerpo verde a juego con las tres cabezas; la panza y el brillo conservan el naranja de «CPU al 100 %»
        Color skin = new Color(0.2f, 0.55f, 0.36f), belly = new Color(1f, 0.7f, 0.3f);
        var body = Geo.Pivot(model, "Body", new Vector3(0, 2f, 0));
        Geo.Ball(body, Vector3.zero, new Vector3(4.5f, 3f, 5f), M(skin));
        Geo.Ball(body, new Vector3(0, -0.5f, 0.8f), new Vector3(3.4f, 2f, 3.6f), M(belly));
        Geo.Ball(body, new Vector3(0, -0.3f, -3f), new Vector3(1.6f, 1.2f, 3f), M(skin));
        for (int i = -1; i <= 1; i++)
        {
            var neck = Geo.Pivot(body, "Neck", new Vector3(i * 1.4f, 1f, 1.6f));
            neck.localRotation = Quaternion.Euler(-30f, i * 25f, 0);
            var head = Geo.Pivot(neck, "Head", new Vector3(0, 3.2f, 0));
            head.rotation = Quaternion.Euler(0, model.eulerAngles.y + i * 18f, 0);
            // Cabeza animada (demonio verde con cuernos); si no está el modelo, la cabeza sencilla
            var headModel = MonsterModel.Spawn("Quaternius/Cute/GreenDemon", head, i == 0 ? 3.2f : 2.6f);
            if (headModel == null)
            {
                Geo.Ball(head, Vector3.zero, new Vector3(1.4f, 1.2f, 1.8f), M(skin));
                Geo.Ball(head, new Vector3(0, -0.3f, 0.8f), new Vector3(1.1f, 0.5f, 1.3f), M(skin * 0.8f));
                Eyes(head, new Vector3(0, 0.35f, 0.6f), 0.4f, 0.28f, new Color(1f, 0.9f, 0.2f));
            }
            // Cuello segmentado
            for (int k = 0; k < 4; k++)
                Geo.Ball(neck, new Vector3(0, 0.4f + k * 0.75f, 0), Vector3.one * (1.25f - k * 0.1f), M(k % 2 == 0 ? skin : skin * 0.82f));
            VFX.Glow(head, new Color(1f, 0.4f, 0.1f, 0.6f), 3f);
            animated.Add(neck);
        }
        var label = Geo.Label(body, "CPU 100%", new Vector3(0, 2.6f, 0), 0.12f, new Color(1f, 0.3f, 0.2f));
        label.fontStyle = FontStyle.Bold;
    }

    void BuildLeviathan()
    {
        Color skin = def.color, fin = new Color(0.2f, 0.6f, 0.75f);
        Transform parent = model;
        Vector3 off = new Vector3(0, 1f, -4f);
        for (int i = 0; i < 6; i++)
        {
            var seg = Geo.Pivot(parent, "Seg" + i, off);
            float s = 2.8f - i * 0.25f;
            Geo.Ball(seg, Vector3.zero, new Vector3(s, s, s * 1.2f), M(skin));
            Geo.ConeObj(seg, new Vector3(0, s * 0.45f, 0), new Vector3(0.6f, 1.2f, 1f), M(fin), new Vector3(-20, 0, 0));
            animated.Add(seg);
            parent = seg;
            off = new Vector3(0, 0.9f, 1.4f);
        }
        var head = Geo.Pivot(parent, "Head", new Vector3(0, 0.6f, 1.6f));
        Geo.Ball(head, Vector3.zero, new Vector3(2.2f, 1.7f, 3f), M(skin));
        Geo.Ball(head, new Vector3(0, -0.6f, 0.8f), new Vector3(1.8f, 0.7f, 2.2f), M(new Color(0.6f, 0.8f, 0.85f)));
        Eyes(head, new Vector3(0, 0.5f, 1.1f), 0.6f, 0.4f, new Color(0.4f, 1f, 0.9f));
        for (int s = -1; s <= 1; s += 2)
            Geo.ConeObj(head, new Vector3(s * 0.9f, 0.6f, -0.4f), new Vector3(0.5f, 1.6f, 0.5f), M(fin), new Vector3(-50, 0, s * -30));
        Geo.Label(head, "SCAN", new Vector3(0, 2f, 0), 0.12f, new Color(0.5f, 0.9f, 1f)).fontStyle = FontStyle.Bold;
    }

    void BuildDragon()
    {
        Color skin = def.color, wing = new Color(0.45f, 0.08f, 0.12f), horn = new Color(0.95f, 0.85f, 0.7f);
        var body = Geo.Pivot(model, "Body", new Vector3(0, 3f, 0));
        Geo.Ball(body, Vector3.zero, new Vector3(3f, 2.6f, 4.6f), M(skin));
        Geo.Ball(body, new Vector3(0, -0.6f, 0.4f), new Vector3(2.2f, 1.6f, 3.4f), M(new Color(1f, 0.55f, 0.3f)));
        var neck = Geo.Pivot(body, "Neck", new Vector3(0, 0.8f, 2f));
        neck.localRotation = Quaternion.Euler(-40, 0, 0);
        Geo.Cyl(neck, new Vector3(0, 1.2f, 0), new Vector3(1f, 1.4f, 1f), M(skin));
        var head = Geo.Pivot(neck, "Head", new Vector3(0, 2.7f, 0.3f));
        head.localRotation = Quaternion.Euler(40, 0, 0);
        Geo.Ball(head, Vector3.zero, new Vector3(1.6f, 1.3f, 2.4f), M(skin));
        Eyes(head, new Vector3(0, 0.4f, 0.8f), 0.45f, 0.3f, new Color(1f, 0.9f, 0.2f));
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.ConeObj(head, new Vector3(s * 0.5f, 0.6f, -0.6f), new Vector3(0.35f, 1.4f, 0.35f), M(horn), new Vector3(-60, 0, s * -10));
            var w = Geo.Pivot(body, "Wing", new Vector3(s * 1.3f, 1f, 0));
            Geo.Box(w, new Vector3(s * 3f, 0, 0), new Vector3(6f, 0.15f, 3.2f), M(wing), new Vector3(0, 0, 0));
            Geo.Box(w, new Vector3(s * 3f, 0.1f, 1.2f), new Vector3(6.2f, 0.25f, 0.3f), M(skin * 0.8f));
            animated.Add(w);
        }
        Geo.Ball(body, new Vector3(0, -0.3f, -3.4f), new Vector3(1.2f, 1f, 3f), M(skin));
        VFX.Glow(head, new Color(1f, 0.4f, 0.1f, 0.5f), 4f, new Vector3(0, -0.3f, 1.2f));
        Geo.Label(body, "1M req/s", new Vector3(0, 2.6f, 0), 0.12f, new Color(1f, 0.4f, 0.3f)).fontStyle = FontStyle.Bold;
    }

    void BuildShadow()
    {
        Color dark = def.color, glow = new Color(0.75f, 0.35f, 1f);
        var body = Geo.Pivot(model, "Body", new Vector3(0, 1.8f, 0));
        Geo.ConeObj(body, new Vector3(0, -1.8f, 0), new Vector3(2.6f, 3.8f, 2.6f), M(dark));
        Geo.Ball(body, new Vector3(0, 1.4f, 0), new Vector3(1.5f, 1.7f, 1.5f), M(dark * 0.8f));
        Geo.Ball(body, new Vector3(0, 1.5f, 0.55f), new Vector3(1.1f, 0.6f, 0.5f), M(Color.black, 0f));
        Eyes(body, new Vector3(0, 1.55f, 0.8f), 0.25f, 0.22f, glow);
        // Corona de "root"
        for (int k = 0; k < 5; k++)
        {
            float a = k * 72f * Mathf.Deg2Rad;
            Geo.ConeObj(body, new Vector3(Mathf.Sin(a) * 0.55f, 2.25f, Mathf.Cos(a) * 0.55f), new Vector3(0.25f, 0.7f, 0.25f), M(new Color(1f, 0.85f, 0.2f), 0.01f, new Color(0.6f, 0.4f, 0f)));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var arm = Geo.Pivot(body, "Arm", new Vector3(s * 1f, 0.6f, 0));
            Geo.Caps(arm, new Vector3(s * 0.3f, -0.8f, 0), new Vector3(0.45f, 1f, 0.45f), M(dark));
            Geo.Ball(arm, new Vector3(s * 0.35f, -1.8f, 0), Vector3.one * 0.6f, M(glow, 0f, glow * 0.7f));
            animated.Add(arm);
        }
        aura = VFX.Glow(body, new Color(0.6f, 0.2f, 0.9f, 0.45f), 7f, new Vector3(0, 0.5f, 0));
        Geo.Label(body, "root", new Vector3(0, 3.4f, 0), 0.12f, glow).fontStyle = FontStyle.Bold;
    }

    void BuildLord()
    {
        Color armor = new Color(0.2f, 0.18f, 0.26f), trim = new Color(0.75f, 0.12f, 0.18f), gold = new Color(0.95f, 0.75f, 0.25f);
        transform.localScale = Vector3.one * 1.6f;
        var body = Geo.Pivot(model, "Body", new Vector3(0, 2.4f, 0));
        Geo.Box(body, Vector3.zero, new Vector3(2.4f, 2.6f, 1.5f), M(armor));
        Geo.Box(body, new Vector3(0, 0.3f, 0.78f), new Vector3(1.4f, 1.6f, 0.08f), M(trim, 0.01f, trim * 0.5f));
        var code = Geo.Label(body, "503", new Vector3(0, 0.3f, 0.85f), 0.08f, Color.white);
        Destroy(code.GetComponent<Billboard>());
        code.transform.localRotation = Quaternion.Euler(0, 180, 0);
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Ball(body, new Vector3(s * 1.45f, 1.1f, 0), new Vector3(1.3f, 1f, 1.3f), M(armor * 1.2f));
            Geo.ConeObj(body, new Vector3(s * 1.5f, 1.5f, 0), new Vector3(0.5f, 1f, 0.5f), M(trim), new Vector3(0, 0, s * -20));
            var leg = Geo.Pivot(model, "Leg", new Vector3(s * 0.6f, 1.2f, 0));
            Geo.Box(leg, new Vector3(0, -0.6f, 0), new Vector3(0.8f, 1.4f, 0.9f), M(armor));
        }
        var head = Geo.Pivot(body, "Head", new Vector3(0, 1.9f, 0));
        Geo.Box(head, Vector3.zero, new Vector3(1.2f, 1.3f, 1.2f), M(armor * 1.3f));
        Geo.Box(head, new Vector3(0, 0.05f, 0.61f), new Vector3(0.9f, 0.18f, 0.05f), M(Color.black, 0f));
        Eyes(head, new Vector3(0, 0.07f, 0.64f), 0.22f, 0.16f, new Color(1f, 0.1f, 0.1f));
        for (int s = -1; s <= 1; s += 2)
            Geo.ConeObj(head, new Vector3(s * 0.6f, 0.5f, 0), new Vector3(0.35f, 1.6f, 0.35f), M(gold), new Vector3(0, 0, s * -35));
        Geo.Cyl(head, new Vector3(0, 0.7f, 0), new Vector3(1.3f, 0.12f, 1.3f), M(gold));
        // Espada "Error 503"
        var arm = Geo.Pivot(body, "SwordArm", new Vector3(1.5f, 0.6f, 0.2f));
        Geo.Caps(arm, new Vector3(0.2f, -0.5f, 0), new Vector3(0.6f, 0.8f, 0.6f), M(armor));
        var sword = Geo.Pivot(arm, "Sword", new Vector3(0.3f, -1.2f, 0.4f));
        Geo.Box(sword, new Vector3(0, 0, 2.2f), new Vector3(0.25f, 0.6f, 4.4f), M(new Color(0.75f, 0.2f, 0.3f), 0.02f, new Color(0.5f, 0.05f, 0.1f)));
        Geo.Box(sword, new Vector3(0, 0, 0), new Vector3(0.3f, 1.4f, 0.3f), M(gold));
        animated.Add(arm);
        // Capa
        var cape = Geo.Pivot(body, "Cape", new Vector3(0, 1.1f, -0.8f));
        Geo.Box(cape, new Vector3(0, -1.6f, 0), new Vector3(2.4f, 3.4f, 0.1f), M(new Color(0.45f, 0.05f, 0.1f), 0.02f));
        animated.Add(cape);
        aura = VFX.Glow(body, new Color(1f, 0.1f, 0.2f, 0.3f), 9f);
    }

    // ------------------------------------------------------------------ Comportamiento

    void Update()
    {
        UpdateFlash();
        if (!Alive) return;
        var player = Player.I;
        if (player == null) return;
        float dt = Time.deltaTime;
        AnimateIdle();

        Vector3 pp = player.transform.position;
        if (Puppet) { PuppetUpdate(player, pp, dt); return; }
        float playerFromArena = Vector3.Distance(new Vector3(pp.x, 0, pp.z), new Vector3(arenaCenter.x, 0, arenaCenter.z));
        if (!engaged)
        {
            if (player.Alive && playerFromArena < def.arenaRadius + 2f)
            {
                engaged = true;
                Game.I.OnBossEngaged(this);
            }
            return;
        }
        if (!player.Alive || playerFromArena > def.arenaRadius + 18f)
        {
            ResetFight();
            Game.I.OnBossReset(this);
            return;
        }
        if (Game.I.Paused) return;

        Vector3 to = pp - transform.position;
        to.y = 0;
        float dist = to.magnitude;

        if (charging)
        {
            chargeTime -= dt;
            Vector3 np = transform.position + chargeDir * 22f * dt;
            // La embestida se detiene contra los muros, el trono o la escalinata
            if (Obstructed(np, radius * 0.5f)) chargeTime = 0f;
            else if (Vector3.Distance(new Vector3(np.x, 0, np.z), new Vector3(arenaCenter.x, 0, arenaCenter.z)) < def.arenaRadius + 4f) SetPos(np);
            if (Vector3.Distance(transform.position, pp) < radius + 1.2f) player.Hurt(damage * 1.2f, transform.position);
            if (monster != null) monster.Moving(true);
            if (chargeTime <= 0f) charging = false;
            if (Random.value < 0.5f) VFX.Dust(transform.position, 3);
            return;
        }

        // Mientras salta, la corrutina lo mueve
        if (leaping) return;

        // «rooted» lo clava en el sitio (onda, carga, combo); «busy» solo le impide empezar otro ataque:
        // así sigue persiguiendo a Cody mientras caen sus ataques a distancia
        if (rooted > 0f) rooted -= dt;
        bool moved = false;
        if (rooted <= 0f)
        {
            if (dist > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 5f);
            moved = Pursue(to, dist, dt);
        }
        if (monster != null) monster.Moving(moved);
        Footsteps(moved, dt);

        if (busy > 0f) { busy -= dt; return; }

        attackTimer -= dt;
        if (attackTimer <= 0f)
        {
            // Con refuerzos en la arena, a veces el ataque va a por uno de ellos; las marionetas lo repiten allí
            Vector3 tp = BossSync.I != null ? BossSync.I.PickTarget(this, pp) : pp;
            var pattern = PickPattern(tp == pp ? dist : Vector3.Distance(new Vector3(tp.x, transform.position.y, tp.z), transform.position));
            DoAttack(pattern, tp);
            if (BossSync.I != null) BossSync.I.OwnerAttack(this, (int)pattern, tp);
            float pace = phase == 3 ? 0.55f : phase == 2 ? 0.75f : 1f;
            attackTimer = (2.2f + Random.value * 1.2f) * pace;
        }
    }

    /// <summary>Persigue a Cody; Lord Downtime además lo rodea cuando lo tiene a tiro de espada.</summary>
    bool Pursue(Vector3 to, float dist, float dt)
    {
        if (def.id == "dragon") return false;
        bool lord = def.id == "lord";
        float reach = radius + (lord ? 2.4f : 3f);
        float v = speed * (phase == 3 ? 1.4f : phase == 2 ? 1.15f : 1f);
        Vector3 dir = to.normalized;
        if (dist > reach)
        {
            if (lord && dist > 13f) v *= 1.5f;   // zancadas largas si Cody se aleja
            return Walk(dir * v * dt);
        }
        if (lord && dist > 0.5f)
        {
            // Lo rodea a distancia de espada; si Cody se le mete debajo, retrocede
            Vector3 side = Vector3.Cross(Vector3.up, dir) * strafeSign;
            Vector3 step = side * 0.45f;
            if (dist < radius + 1.7f) step -= dir * 0.8f;
            if (!Walk(step * v * dt)) strafeSign = -strafeSign;
            return true;
        }
        return false;
    }

    /// <summary>Pisadas: polvo, sonido y un leve temblor con los jefes pesados.</summary>
    void Footsteps(bool moved, float dt)
    {
        if (!moved || hoverBase > 0f) { stepTimer = 0.15f; return; }
        stepTimer -= dt;
        if (stepTimer > 0f) return;
        stepTimer = def.id == "lord" ? 0.42f : 0.5f;
        VFX.Dust(transform.position, def.id == "lord" ? 5 : 3);
        AudioFx.Play("step", 0.5f);
        if (def.id == "lord" && Player.I != null && Vector3.Distance(Player.I.transform.position, transform.position) < 18f) CameraRig.Shake(0.07f);
    }

    bool Walk(Vector3 delta)
    {
        if (TryStep(delta)) return true;
        // Si algo estorba, se desliza por un lado en vez de quedarse parado
        Vector3 side = Vector3.Cross(Vector3.up, delta.normalized) * delta.magnitude;
        return TryStep((delta + side) * 0.7f) || TryStep((delta - side) * 0.7f);
    }

    bool TryStep(Vector3 delta)
    {
        Vector3 np = transform.position + delta;
        if (Obstructed(np, radius * 0.5f)) return false;
        if (Vector3.Distance(new Vector3(np.x, 0, np.z), new Vector3(arenaCenter.x, 0, arenaCenter.z)) > def.arenaRadius) return false;
        SetPos(np);
        return true;
    }

    void SetPos(Vector3 p)
    {
        p.y = World.Height(p.x, p.z) + hoverBase;
        transform.position = p;
    }

    Pattern PickPattern(float dist)
    {
        if (def.id == "lord")
        {
            // De cerca, la espada; de lejos, se planta encima de un salto
            if (dist < radius + 5f && Random.value < 0.6f) return Pattern.Cleave;
            if (dist > 12f && Random.value < 0.5f) return Pattern.Leap;
        }
        var options = new List<Pattern>();
        switch (def.id)
        {
            case "golem": options.AddRange(new[] { Pattern.Slam, Pattern.Barrage, Pattern.Shockwave }); break;
            case "hidra":
                options.AddRange(new[] { Pattern.Barrage, Pattern.Charge, Pattern.Slam });
                if (hp < maxHp * 0.5f) options.Add(Pattern.Summon);
                break;
            case "leviatan": options.AddRange(new[] { Pattern.Shockwave, Pattern.Rain, Pattern.Charge }); break;
            case "dragon": options.AddRange(new[] { Pattern.Barrage, Pattern.Rain, Pattern.Barrage, Pattern.Charge }); break;
            case "sombra": options.AddRange(new[] { Pattern.Teleport, Pattern.Barrage, Pattern.Slam, Pattern.Summon }); break;
            default:
                options.AddRange(new[] { Pattern.Slam, Pattern.Charge, Pattern.Shockwave });
                if (phase >= 2) options.AddRange(new[] { Pattern.Summon, Pattern.Rain });
                if (phase >= 3) options.AddRange(new[] { Pattern.Barrage, Pattern.Rain, Pattern.Teleport });
                break;
        }
        return options[Random.Range(0, options.Count)];
    }

    void DoAttack(Pattern p, Vector3 target)
    {
        if (monster != null) monster.Attack();
        Color danger = new Color(1f, 0.2f, 0.15f);
        switch (p)
        {
            case Pattern.Slam:
            {
                float r = def.id == "lord" ? 7f : 5.5f;
                float delay = phase == 3 ? 0.75f : 1.05f;
                VFX.Telegraph(target, r, delay, danger);
                busy = delay + 0.3f;
                rooted = 0.45f;
                StartCoroutine(Delayed(delay, () => Explode(target, r, damage * 1.3f, def.color + new Color(0.4f, 0.3f, 0.2f))));
                if (phase == 3)
                    StartCoroutine(Delayed(0.5f, () =>
                    {
                        Vector3 t2 = Player.I.transform.position;
                        VFX.Telegraph(t2, r, delay, danger);
                        StartCoroutine(Delayed(delay, () => Explode(t2, r, damage * 1.3f, danger)));
                    }));
                break;
            }
            case Pattern.Shockwave:
            {
                VFX.Telegraph(transform.position, 4f, 0.7f, danger);
                busy = rooted = 1.6f;
                StartCoroutine(Delayed(0.7f, () => StartCoroutine(Wave(transform.position, def.arenaRadius + 4f, 1.4f))));
                break;
            }
            case Pattern.Barrage:
            {
                int count = def.id == "dragon" ? 16 : def.id == "hidra" ? 9 : phase == 3 ? 14 : 6;
                float spread = def.id == "dragon" ? 80f : 50f;
                busy = 0.9f;
                rooted = def.id == "lord" ? 0.3f : 0.9f;
                StartCoroutine(Barrage(count, spread));
                break;
            }
            case Pattern.Charge:
            {
                Vector3 dir = target - transform.position;
                dir.y = 0;
                chargeDir = dir.normalized;
                VFX.Telegraph(transform.position + chargeDir * 6f, 3f, 0.6f, danger);
                busy = rooted = 0.6f;
                StartCoroutine(Delayed(0.6f, () => { charging = true; chargeTime = Mathf.Min(1.2f, dir.magnitude / 22f + 0.3f); }));
                AudioFx.Play("roar", 0.7f);
                break;
            }
            case Pattern.Summon:
            {
                if (summonCount > 10) { DoAttack(Pattern.Slam, target); return; }
                busy = 1f;
                rooted = 0.6f;
                var minion = new SpawnDef(def.id == "lord" ? "Error 503" : def.id == "sombra" ? "Credencial Filtrada" : "Proceso Zombi",
                                          def.id == "lord" || def.id == "sombra" ? EnemyKind.Wraith : EnemyKind.Bug,
                                          def.color * 1.3f, Vector2.zero, 0, 0, Mathf.Max(1, Player.I.Level - 1));
                for (int i = 0; i < 3; i++)
                {
                    var off = Random.insideUnitCircle.normalized * 6f;
                    var pos = World.Ground(transform.position.x + off.x, transform.position.z + off.y);
                    VFX.Pillar(pos, def.color + new Color(0.3f, 0.3f, 0.3f), 5f);
                    var e = Enemy.Create(minion, pos);
                    e.home = arenaCenter;
                    e.leash = def.arenaRadius + 10f;
                    summonCount++;
                }
                AudioFx.Play("summon", 0.7f);
                break;
            }
            case Pattern.Rain:
            {
                busy = 0.8f;
                rooted = 0.4f;
                int n = phase == 3 ? 9 : 6;
                for (int i = 0; i < n; i++)
                {
                    var off = Random.insideUnitCircle * 7f;
                    Vector3 t = target + new Vector3(off.x, 0, off.y);
                    float delay = 0.9f + i * 0.12f;
                    VFX.Telegraph(t, 2.6f, delay, danger);
                    StartCoroutine(Delayed(delay, () => Explode(t, 2.6f, damage * 0.8f, def.color + new Color(0.5f, 0.3f, 0.2f))));
                }
                break;
            }
            case Pattern.Teleport:
            {
                VFX.Burst(Center, new Color(0.6f, 0.2f, 0.9f), 30, 8f, 0.6f, 0.6f);
                var off = Random.insideUnitCircle.normalized * 7f;
                Vector3 np = target + new Vector3(off.x, 0, off.y);
                if (Vector3.Distance(new Vector3(np.x, 0, np.z), new Vector3(arenaCenter.x, 0, arenaCenter.z)) > def.arenaRadius || Obstructed(np, radius * 0.5f)) np = arenaCenter;
                SetPos(np);
                VFX.Burst(Center, new Color(0.6f, 0.2f, 0.9f), 30, 8f, 0.6f, 0.6f);
                AudioFx.Play("blink", 0.6f);
                busy = 0.4f;
                attackTimer = 0.5f;
                break;
            }
            case Pattern.Cleave:
            {
                int hits = phase >= 2 ? 3 : 2;
                float delay = phase == 3 ? 0.4f : 0.55f;
                busy = rooted = hits * (delay + 0.25f) + 0.2f;
                StartCoroutine(Cleave(hits, delay));
                break;
            }
            case Pattern.Leap:
            {
                // Aterriza donde está Cody, sin salirse de la arena ni caer sobre el trono
                Vector3 flat = target - arenaCenter;
                flat.y = 0;
                if (flat.magnitude > def.arenaRadius - 3f) target = arenaCenter + flat.normalized * (def.arenaRadius - 3f);
                target.y = World.Height(target.x, target.z);
                if (Obstructed(target, radius * 0.5f)) { DoAttack(Pattern.Slam, target); return; }
                busy = 1.9f;
                StartCoroutine(Leap(target));
                break;
            }
        }
    }

    /// <summary>Combo de espada: tajos telegrafiados delante de él, avanzando un paso con cada uno.</summary>
    System.Collections.IEnumerator Cleave(int hits, float delay)
    {
        for (int i = 0; i < hits; i++)
        {
            if (!Alive || !engaged || Player.I == null) yield break;
            Vector3 fwd = Player.I.transform.position - transform.position;
            fwd.y = 0;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            fwd.Normalize();
            transform.rotation = Quaternion.LookRotation(fwd);
            Vector3 spot = transform.position + fwd * (radius + 2.4f);
            VFX.Telegraph(spot, 4.2f, delay, new Color(1f, 0.2f, 0.15f));
            if (monster != null) monster.Attack();
            AudioFx.Play("swing", 0.8f);
            yield return new WaitForSeconds(delay);
            if (!Alive || !engaged) yield break;
            // Avanza con el tajo, sin llegar a pisar a Cody
            Vector3 gap = Player.I.transform.position - transform.position;
            gap.y = 0;
            float lunge = Mathf.Clamp(gap.magnitude - (radius + 1.8f), 0f, 2.2f);
            if (lunge > 0.05f) Walk(fwd * lunge);
            Explode(spot, 4.2f, damage * 1.1f, new Color(1f, 0.3f, 0.25f));
            yield return new WaitForSeconds(0.25f);
        }
    }

    /// <summary>Salto aplastante: se agacha, vuela en arco y cae sobre el punto marcado.</summary>
    System.Collections.IEnumerator Leap(Vector3 target)
    {
        leaping = true;
        if (monster != null) monster.Moving(false);
        Vector3 from = transform.position;
        const float crouch = 0.4f, flight = 0.95f;
        VFX.Telegraph(target, 6.5f, crouch + flight, new Color(1f, 0.2f, 0.15f));
        AudioFx.Play("roar", 0.7f);
        float t = 0f;
        while (t < crouch)
        {
            t += Time.deltaTime;
            model.localScale = new Vector3(1f + 0.12f * t / crouch, 1f - 0.22f * t / crouch, 1f + 0.12f * t / crouch);
            yield return null;
        }
        model.localScale = Vector3.one;
        VFX.Dust(from, 14);
        Vector3 look = target - from;
        look.y = 0;
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        t = 0f;
        while (t < flight)
        {
            if (!Alive || !engaged) { leaping = false; yield break; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / flight);
            Vector3 p = Vector3.Lerp(from, target, k);
            p.y = Mathf.Lerp(from.y, target.y, k) + Mathf.Sin(k * Mathf.PI) * 9f;
            transform.position = p;
            yield return null;
        }
        SetPos(target);
        leaping = false;
        rooted = 0.5f;
        if (!Alive || !engaged) yield break;
        Explode(target, 6.5f, damage * 1.4f, new Color(1f, 0.3f, 0.2f));
        CameraRig.Shake(0.7f);
        VFX.Dust(target, 18);
        if (phase >= 2) StartCoroutine(Wave(target, 14f, 0.9f));
    }

    System.Collections.IEnumerator Delayed(float t, System.Action a)
    {
        yield return new WaitForSeconds(t);
        if (Alive && engaged) a();
    }

    System.Collections.IEnumerator Barrage(int count, float spread)
    {
        for (int i = 0; i < count; i++)
        {
            if (!Alive || Player.I == null) yield break;
            Vector3 origin = Center + transform.forward * radius + Vector3.up * (def.id == "dragon" ? 1f : 0.5f);
            Vector3 aim = (Player.I.transform.position + Vector3.up - origin).normalized;
            float angle = count > 1 ? Mathf.Lerp(-spread / 2f, spread / 2f, (float)i / (count - 1)) : 0f;
            aim = Quaternion.Euler(0, angle * (i % 2 == 0 ? 1 : -1) * 0.5f + Random.Range(-6f, 6f), 0) * aim;
            Color c = def.id == "dragon" ? new Color(1f, 0.35f, 0.2f) : def.id == "sombra" ? new Color(0.7f, 0.3f, 1f) : def.color + new Color(0.3f, 0.3f, 0.2f);
            string shape = def.id == "golem" ? "rock" : def.id == "dragon" ? "cube" : "orb";
            Projectile.Spawn(origin, aim, def.id == "dragon" ? 20f : 15f, damage * 0.6f, false, c, def.id == "golem" ? 1f : 0.55f, shape);
            AudioFx.Play("shoot_enemy", 0.35f);
            yield return new WaitForSeconds(def.id == "dragon" ? 0.06f : 0.12f);
        }
    }

    System.Collections.IEnumerator Wave(Vector3 origin, float maxR, float duration)
    {
        VFX.Ring(origin, new Color(1f, 0.5f, 0.3f, 0.9f), maxR, duration);
        AudioFx.Play("slam", 0.8f);
        CameraRig.Shake(0.4f);
        float t = 0f;
        bool hit = false;
        while (t < duration)
        {
            t += Time.deltaTime;
            float r = maxR * (1f - Mathf.Pow(1f - t / duration, 2f));
            var pl = Player.I;
            if (!hit && pl != null)
            {
                float d = Vector3.Distance(new Vector3(pl.transform.position.x, 0, pl.transform.position.z), new Vector3(origin.x, 0, origin.z));
                if (Mathf.Abs(d - r) < 1.2f && pl.transform.position.y < World.Height(pl.transform.position.x, pl.transform.position.z) + 1.5f)
                {
                    pl.Hurt(damage, origin);
                    hit = true;
                }
            }
            yield return null;
        }
    }

    void Explode(Vector3 p, float r, float dmg, Color c)
    {
        VFX.Burst(p + Vector3.up, c, 26, 9f, 0.8f, 0.6f, 0.6f);
        VFX.Ring(p, new Color(c.r, c.g, c.b, 0.9f), r);
        AudioFx.Play("slam", 0.7f);
        CameraRig.Shake(0.3f);
        var pl = Player.I;
        if (pl != null && Vector3.Distance(new Vector3(pl.transform.position.x, 0, pl.transform.position.z), new Vector3(p.x, 0, p.z)) < r)
            pl.Hurt(dmg, p);
    }

    void AnimateIdle()
    {
        float t = Time.time;
        switch (def.id)
        {
            case "golem":
            case "sombra":
                for (int i = 0; i < animated.Count; i++)
                    animated[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 2f + i * Mathf.PI) * 15f, 0, 0);
                model.localPosition = new Vector3(0, def.id == "sombra" ? 0.6f + Mathf.Sin(t * 2f) * 0.3f : 0f, 0);
                break;
            case "hidra":
                for (int i = 0; i < animated.Count; i++)
                    animated[i].localRotation = Quaternion.Euler(-30f + Mathf.Sin(t * 2.4f + i * 1.3f) * 12f, (i - 1) * 25f + Mathf.Sin(t * 1.7f + i) * 10f, 0);
                break;
            case "leviatan":
                for (int i = 0; i < animated.Count; i++)
                    animated[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f - i * 0.6f) * 10f - 8f, Mathf.Sin(t - i * 0.5f) * 8f, 0);
                break;
            case "dragon":
                for (int i = 0; i < animated.Count; i++)
                    animated[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 30f * (i == 0 ? 1 : -1));
                model.localPosition = new Vector3(0, Mathf.Sin(t * 3f) * 0.5f, 0);
                break;
            default:
                if (animated.Count > 0) animated[0].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * 20f - 20f, 0, 0);
                if (animated.Count > 1) animated[1].localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 8f + 8f, 0, 0);
                if (aura != null) aura.transform.localScale = Vector3.one * (9f + Mathf.Sin(t * 4f) * 1.2f) * (phase == 3 ? 1.4f : 1f);
                break;
        }
    }

    protected override void OnHit(float amount)
    {
        AudioFx.Play("hit", 0.7f);
        if (Puppet)
        {
            // Jefe de otro jugador: aquí no muere; el golpe viaja a su dueño, que es quien lleva la cuenta de la vida
            hp = Mathf.Max(hp, 1f);
            if (BossSync.I != null) BossSync.I.Hurt(this, amount / maxHp);
            return;
        }
        if (def.id != "lord")
        {
            // Todos los jefes tienen dos fases de furia: atacan más rápido, lanzan más proyectiles y piden refuerzos
            if (phase == 1 && hp < maxHp * 0.6f) Enrage(2, "¡Se enfurece! Ataca más rápido");
            else if (phase == 2 && hp < maxHp * 0.28f) Enrage(3, "¡Furia final! Esquiva y remata");
            return;
        }
        if (phase == 1 && hp < maxHp * 0.66f) ChangePhase(2, Story.LordPhase2, new Color(0.6f, 0.1f, 0.6f));
        else if (phase == 2 && hp < maxHp * 0.33f) ChangePhase(3, Story.LordPhase3, new Color(1f, 0.15f, 0.1f));
    }

    void Enrage(int p, string text)
    {
        phase = p;
        busy = rooted = 1.2f;
        attackTimer = 0.8f;
        if (monster != null) monster.Emote("victory");
        Color c = p == 3 ? new Color(1f, 0.2f, 0.1f) : new Color(1f, 0.55f, 0.1f);
        VFX.Pillar(transform.position, c, 16f);
        VFX.Ring(transform.position, c, 18f, 0.8f);
        VFX.Burst(Center, c, 50, 12f, 0.8f, 1f);
        CameraRig.Shake(0.7f);
        AudioFx.Play("roar", 0.9f);
        transform.localScale *= 1.12f;
        if (Game.I != null)
        {
            Game.I.ui.BigText(def.name, text);
            // Refuerzos: dos esbirros junto al jefe
            for (int k = 0; k < 2; k++)
            {
                var minion = new SpawnDef(def.id == "sombra" ? "Credencial Filtrada" : "Proceso Zombi", def.id == "sombra" ? EnemyKind.Wraith : EnemyKind.Bug,
                                          def.color, new Vector2(transform.position.x, transform.position.z), 4f, 1, Mathf.Max(1, level - 1));
                float a = k * Mathf.PI + Random.value;
                Enemy.Create(minion, World.Ground(transform.position.x + Mathf.Cos(a) * 5f, transform.position.z + Mathf.Sin(a) * 5f));
            }
        }
    }

    void ChangePhase(int p, string[] lines, Color c)
    {
        phase = p;
        busy = rooted = 1.5f;
        attackTimer = 2f;
        speed += 0.6f;
        if (monster != null) monster.Emote("victory");
        VFX.Pillar(transform.position, c, 20f);
        VFX.Ring(transform.position, c, 25f, 1f);
        CameraRig.Shake(0.8f);
        if (aura != null) aura.GetComponent<Renderer>().sharedMaterial = Mat.FX(new Color(c.r, c.g, c.b, 0.45f));
        Game.I.OnBossPhase(this, lines);
    }

    // ------------------------------------------------------------------ Jefes en equipo (multijugador)

    /// <summary>Lo simula otro jugador: aquí solo copia lo que su dueño envía.</summary>
    public bool Puppet { get; private set; }
    /// <summary>Creado solo para ayudar a otro jugador (no es el jefe de tu misión).</summary>
    public bool Reinforcement;
    public float LastNet;
    public int Helpers { get; private set; }
    public float BaseMaxHp { get { return baseMaxHp; } }
    float baseMaxHp, baseDamage, netRot;
    Vector3 netPos;
    bool hasNet;

    /// <summary>Vuelve a su estado inicial: vida completa, sin la velocidad ni el tamaño ganados con la furia.</summary>
    void ResetFight()
    {
        engaged = false;
        SetHelpers(0);
        hp = maxHp;
        phase = 1;
        charging = leaping = false;
        busy = rooted = 0f;
        StopAllCoroutines();
        speed = baseSpeed;
        transform.localScale = baseScale;
        model.localScale = Vector3.one;
        attackTimer = 2.5f;
        transform.position = arenaCenter;
        if (monster != null) monster.Moving(false);
    }

    /// <summary>Cada jugador que se une a la pelea sube la dificultad: +80 % de vida y +25 % de daño.</summary>
    public void SetHelpers(int n)
    {
        if (n == Helpers || baseMaxHp <= 0f) return;
        float frac = Mathf.Clamp01(hp / maxHp);
        Helpers = n;
        maxHp = baseMaxHp * (1f + 0.8f * n);
        hp = Mathf.Max(1f, maxHp * frac);
        damage = baseDamage * (1f + 0.25f * n);
    }

    public void BecomePuppet()
    {
        if (Puppet) return;
        ResetFight();
        Puppet = true;
        engaged = true;   // sus ataques retardados solo caen mientras «pelea»
        hasNet = false;
        LastNet = Time.unscaledTime;
    }

    /// <summary>Deja de ser una marioneta: vuelve a ser tu jefe, esperando en su arena.</summary>
    public void ReleasePuppet()
    {
        if (!Puppet) return;
        Puppet = false;
        ResetFight();
    }

    public void NetState(float frac, Vector3 pos, float rot, int ph, int helpers)
    {
        LastNet = Time.unscaledTime;
        Helpers = helpers;
        damage = baseDamage * (1f + 0.25f * helpers);
        hp = Mathf.Max(1f, maxHp * Mathf.Clamp01(frac));
        netPos = pos;
        netRot = rot;
        if (!hasNet)
        {
            hasNet = true;
            SetPos(pos);
            transform.rotation = Quaternion.Euler(0, rot, 0);
        }
        while (phase < ph && phase < 3) NetPhase(phase + 1);
    }

    void NetPhase(int p)
    {
        phase = p;
        Color c = def.id == "lord" ? (p == 3 ? new Color(1f, 0.15f, 0.1f) : new Color(0.6f, 0.1f, 0.6f)) : (p == 3 ? new Color(1f, 0.2f, 0.1f) : new Color(1f, 0.55f, 0.1f));
        VFX.Pillar(transform.position, c, 16f);
        VFX.Ring(transform.position, c, 18f, 0.8f);
        AudioFx.Play("roar", 0.8f);
        if (monster != null) monster.Emote("victory");
        if (def.id != "lord") transform.localScale *= 1.12f;
        else if (aura != null) aura.GetComponent<Renderer>().sharedMaterial = Mat.FX(new Color(c.r, c.g, c.b, 0.45f));
    }

    /// <summary>El dueño lanzó un ataque: se repite aquí en el mismo sitio, y si te pilla dentro, te hace daño.</summary>
    public void NetAttack(int pattern, Vector3 target)
    {
        if (!Puppet || !Alive || pattern < 0 || pattern > (int)Pattern.Leap) return;
        var p = (Pattern)pattern;
        // Los esbirros y los saltos de sitio los decide el dueño: aquí solo se ve el gesto
        if (p == Pattern.Summon || p == Pattern.Teleport) { if (monster != null) monster.Attack(); return; }
        DoAttack(p, target);
    }

    void PuppetUpdate(Player player, Vector3 pp, float dt)
    {
        if (Game.I.Paused) return;
        if (charging)
        {
            chargeTime -= dt;
            Vector3 np = transform.position + chargeDir * 22f * dt;
            if (Obstructed(np, radius * 0.5f)) chargeTime = 0f;
            else if (Vector3.Distance(new Vector3(np.x, 0, np.z), new Vector3(arenaCenter.x, 0, arenaCenter.z)) < def.arenaRadius + 4f) SetPos(np);
            if (Vector3.Distance(transform.position, pp) < radius + 1.2f) player.Hurt(damage * 1.2f, transform.position);
            if (monster != null) monster.Moving(true);
            if (chargeTime <= 0f) charging = false;
            return;
        }
        if (leaping || !hasNet) return;
        Vector3 to = netPos - transform.position;
        to.y = 0f;
        float d = to.magnitude;
        bool moved = d > 0.3f;
        if (d > 25f) SetPos(netPos);
        else if (d > 0.05f) SetPos(transform.position + to * Mathf.Min(1f, Mathf.Max(6f, d * 5f) * dt / d));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, netRot, 0), 1f - Mathf.Exp(-dt * 8f));
        if (monster != null) monster.Moving(moved);
        Footsteps(moved, dt);
    }

    /// <summary>El jefe cayó en la partida de su dueño: cae aquí también.</summary>
    public void NetDie()
    {
        engaged = false;
        hp = 0f;
        StopAllCoroutines();
        VFX.Burst(Center, def.color + new Color(0.4f, 0.4f, 0.4f), 80, 14f, 1f, 1.4f, 0.4f);
        VFX.Pillar(transform.position, new Color(1f, 0.85f, 0.4f), 25f);
        VFX.Ring(transform.position, new Color(1f, 0.9f, 0.5f), 30f, 1.2f);
        CameraRig.Shake(1f);
        AudioFx.Play("boss_down", 1f);
        Destroy(gameObject);
    }

    protected override void Die()
    {
        if (Puppet) { hp = 1f; return; }
        engaged = false;
        StopAllCoroutines();
        VFX.Burst(Center, def.color + new Color(0.4f, 0.4f, 0.4f), 80, 14f, 1f, 1.4f, 0.4f);
        VFX.Pillar(transform.position, new Color(1f, 0.85f, 0.4f), 25f);
        VFX.Ring(transform.position, new Color(1f, 0.9f, 0.5f), 30f, 1.2f);
        CameraRig.Shake(1f);
        AudioFx.Play("boss_down", 1f);
        Game.I.OnBossDefeated(this);
        Destroy(gameObject);
    }
}
