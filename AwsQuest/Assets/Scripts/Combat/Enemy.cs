using UnityEngine;

/// <summary>Enemigo normal: patrulla, persigue, telegrafía su ataque y suelta botín.</summary>
public class Enemy : Unit
{
    enum AI { Wander, Chase, Windup, Attack, Recover, Dead }

    public EnemyKind kind;
    public Vector3 home;
    public float leash = 30f;
    public bool fromDungeon;
    public SpawnDef spawn;

    // Enemigos compartidos en multijugador (ver EnemySync): hueco del mundo al que pertenece, y si aquí es una
    // marioneta que sigue lo que envía su dueño.
    public int slot = -1, Owner, AttackCount;
    public float LastNet;
    public bool NetKilled;
    bool remote, reward = true;
    Vector3 netPos;
    float lunge;
    public bool Puppet { get { return remote; } }
    public int NetAI { get { return ai == AI.Dead ? 0 : (int)ai; } }

    /// <summary>Último momento en que un enemigo estuvo en combate cerca de Cody (para la música de batalla).</summary>
    public static float LastCombat = -100f;

    AI ai = AI.Wander;
    float timer, speed = 4f, aggroRange = 14f, attackRange = 2.2f;
    Vector3 wanderTarget, lungeDir;
    Transform model;
    Transform[] legs;
    float anim;
    bool ranged;
    Color color;
    MonsterModel monster;

    public static Enemy Create(SpawnDef def, Vector3 pos, int levelOverride = -1)
    {
        var go = new GameObject(def.name);
        go.transform.position = pos;
        var e = go.AddComponent<Enemy>();
        e.spawn = def;
        e.kind = def.kind;
        e.displayName = def.name;
        e.level = levelOverride > 0 ? levelOverride : def.level;
        e.color = def.color;
        e.home = pos;
        e.Setup();
        return e;
    }

    void Setup()
    {
        maxHp = hp = (58f + level * 35f) * Game.PartyScale * Game.ThreatScale;      // dificultad aumentada (y por jugadores en la sala)
        damage = (9f + level * 3.6f) * Mathf.Sqrt(Game.PartyScale * Game.ThreatScale);
        ranged = kind == EnemyKind.Drone || kind == EnemyKind.Wraith;
        attackRange = ranged ? 11f : 2.4f;
        speed = kind == EnemyKind.Slime ? 3.2f : kind == EnemyKind.Rockling ? 3f : 4.4f;
        radius = kind == EnemyKind.Rockling ? 1.2f : 0.9f;
        model = Geo.Pivot(transform, "Model", Vector3.zero);
        BuildRig();
        Geo.Label(transform, displayName + "  Nv " + level, new Vector3(0, radius * 2f + 1.3f, 0), 0.042f, new Color(1f, 0.88f, 0.85f));
        AddBodyCollider(radius * 0.7f, 2f);
        CacheRenderers();
        wanderTarget = home;
    }

    /// <summary>Modelo concreto para el próximo enemigo que se cree (p. ej. el calamar del lago).</summary>
    public static string ModelOverride;

    void BuildRig()
    {
        Color dark = color * 0.5f;
        dark.a = 1f;
        Material body = Mat.Character(color, 0.025f);
        Material darkM = Mat.Character(dark, 0.015f);
        Material eyeW = Mat.Character(Color.white, 0.01f);
        Material eyeB = Mat.Character(new Color(0.8f, 0.05f, 0.1f), 0f, new Color(0.6f, 0f, 0f));
        legs = new Transform[0];
        // Monstruos animados; cada tipo alterna entre dos modelos según su nombre para dar variedad
        int variant = Mathf.Abs(displayName.GetHashCode()) % 2;
        string modelName = ModelOverride;
        ModelOverride = null;
        float tall = 2f;
        if (modelName == null)
            switch (kind)
            {
                case EnemyKind.Slime: modelName = variant == 0 ? "Slime" : "Quaternius/Cute/Mushroom"; tall = 1.5f; break;
                case EnemyKind.Drone: modelName = variant == 0 ? "Quaternius/Cute/Bee" : "Quaternius/Cute/Bat"; tall = 1.5f; break;
                case EnemyKind.Wraith: modelName = variant == 0 ? "Quaternius/Cute/Ghost" : "Quaternius/Cute/Skull"; tall = 2.1f; break;
                case EnemyKind.Bug: modelName = variant == 0 ? "Quaternius/Cute/Crab" : "Quaternius/Cute/Alien"; tall = 1.7f; break;
                case EnemyKind.Rockling: modelName = variant == 0 ? "Quaternius/Cute/Cactus" : "Quaternius/Cute/Cyclops"; tall = 2.3f; break;
            }
        if (modelName != null)
        {
            monster = MonsterModel.Spawn(modelName, model, tall, modelName.Contains("/") ? (Color?)null : color);
            if (monster != null)
            {
                if (kind == EnemyKind.Drone) monster.transform.localPosition = new Vector3(0, 1.2f, 0);
                var sh = Geo.Mesh(Geo.FlatQuad, transform, "Sombra", new Vector3(0, 0.08f, 0), Vector3.one * radius * 2.4f, Mat.DecalInstance(new Color(0, 0, 0, 0.35f), Mat.SoftDot));
                sh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }
        }
        switch (kind)
        {
            case EnemyKind.Bug:
            {
                Geo.Ball(model, new Vector3(0, 0.8f, 0), new Vector3(1.4f, 1f, 1.6f), body);
                Geo.Ball(model, new Vector3(0, 1f, 0.75f), new Vector3(0.9f, 0.75f, 0.8f), darkM);
                legs = new Transform[6];
                for (int i = 0; i < 6; i++)
                {
                    int side = i < 3 ? -1 : 1;
                    var leg = Geo.Pivot(model, "Leg", new Vector3(side * 0.6f, 0.75f, (i % 3 - 1) * 0.45f));
                    Geo.Box(leg, new Vector3(side * 0.4f, -0.15f, 0), new Vector3(0.8f, 0.1f, 0.1f), darkM, new Vector3(0, 0, side * -35f));
                    legs[i] = leg;
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    Geo.Ball(model, new Vector3(s * 0.25f, 1.15f, 1.05f), Vector3.one * 0.26f, eyeW);
                    Geo.Ball(model, new Vector3(s * 0.25f, 1.15f, 1.15f), Vector3.one * 0.13f, eyeB);
                    Geo.Box(model, new Vector3(s * 0.2f, 1.6f, 0.9f), new Vector3(0.05f, 0.6f, 0.05f), darkM, new Vector3(20, 0, -s * 20f));
                }
                break;
            }
            case EnemyKind.Slime:
            {
                Geo.Ball(model, new Vector3(0, 0.7f, 0), new Vector3(1.6f, 1.3f, 1.6f), body);
                Geo.Ball(model, new Vector3(0, 1.25f, 0), new Vector3(0.9f, 0.6f, 0.9f), Mat.Character(Color.Lerp(color, Color.white, 0.35f), 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Geo.Ball(model, new Vector3(s * 0.3f, 0.95f, 0.68f), Vector3.one * 0.3f, eyeW);
                    Geo.Ball(model, new Vector3(s * 0.3f, 0.95f, 0.8f), Vector3.one * 0.14f, Mat.Character(Color.black, 0f));
                }
                Geo.Box(model, new Vector3(0, 0.6f, 0.78f), new Vector3(0.5f, 0.08f, 0.05f), Mat.Character(Color.black, 0f));
                break;
            }
            case EnemyKind.Drone:
            {
                var core = Geo.Pivot(model, "Core", new Vector3(0, 1.8f, 0));
                Geo.Ball(core, Vector3.zero, Vector3.one * 1.1f, body);
                Geo.Ball(core, new Vector3(0, 0, 0.45f), Vector3.one * 0.45f, eyeW);
                Geo.Ball(core, new Vector3(0, 0, 0.62f), Vector3.one * 0.22f, eyeB);
                var ring = Geo.Cyl(core, Vector3.zero, new Vector3(2f, 0.04f, 2f), darkM);
                ring.AddComponent<Spinner>().speed = new Vector3(0, 300, 0);
                for (int s = -1; s <= 1; s += 2)
                    Geo.Box(core, new Vector3(s * 0.8f, 0.1f, 0), new Vector3(0.6f, 0.06f, 0.4f), Mat.Character(Color.white, 0.01f), new Vector3(0, 0, s * 15f));
                break;
            }
            case EnemyKind.Rockling:
            {
                Geo.Box(model, new Vector3(0, 1.2f, 0), new Vector3(1.6f, 1.6f, 1.3f), body, new Vector3(0, 12, 5));
                Geo.Box(model, new Vector3(0, 2.2f, 0.1f), new Vector3(1f, 0.8f, 0.9f), darkM, new Vector3(0, -10, 0));
                Geo.Box(model, new Vector3(0, 2.25f, 0.56f), new Vector3(0.6f, 0.15f, 0.05f), Mat.Character(new Color(0.4f, 0.9f, 1f), 0f, new Color(0.2f, 0.7f, 1f)));
                legs = new Transform[2];
                for (int s = -1; s <= 1; s += 2)
                {
                    var arm = Geo.Pivot(model, "Arm", new Vector3(s * 1f, 1.6f, 0));
                    Geo.Box(arm, new Vector3(0, -0.5f, 0), new Vector3(0.55f, 1.1f, 0.55f), darkM);
                    legs[s < 0 ? 0 : 1] = arm;
                }
                break;
            }
            case EnemyKind.Wraith:
            {
                var core = Geo.Pivot(model, "Core", new Vector3(0, 1.4f, 0));
                Geo.ConeObj(core, new Vector3(0, -1.2f, 0), new Vector3(1.4f, 2.2f, 1.4f), body);
                Geo.Ball(core, new Vector3(0, 1.1f, 0), new Vector3(1f, 1.1f, 1f), body);
                Geo.ConeObj(core, new Vector3(0, 1.45f, -0.1f), new Vector3(1.1f, 0.9f, 1.1f), darkM, new Vector3(-15, 0, 0));
                for (int s = -1; s <= 1; s += 2)
                    Geo.Ball(core, new Vector3(s * 0.2f, 1.15f, 0.43f), new Vector3(0.2f, 0.12f, 0.1f), Mat.Character(new Color(1f, 0.9f, 0.3f), 0f, new Color(1f, 0.8f, 0.2f)));
                VFX.Glow(core, new Color(color.r, color.g, color.b, 0.5f), 3.5f, new Vector3(0, 0.6f, 0));
                break;
            }
        }
        // Sombra falsa (barata, sin coste de luz)
        var shadow = Geo.Mesh(Geo.FlatQuad, transform, "Sombra", new Vector3(0, 0.08f, 0), Vector3.one * radius * 2.4f,
                              Mat.DecalInstance(new Color(0, 0, 0, 0.35f), Mat.SoftDot));
        shadow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        UpdateFlash();
        if (ai == AI.Dead) return;
        if (frozen > 0f) { frozen -= Time.deltaTime; return; }   // congelado por el Mandoble Glacier
        var player = Player.I;
        if (player == null) return;
        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        if (ai != AI.Wander && ai != AI.Dead && (player.transform.position - pos).sqrMagnitude < 20f * 20f) LastCombat = Time.time;
        if (remote) { PuppetUpdate(player, dt); Animate(dt); return; }
        // Objetivo: el jugador más cercano, sea el de esta pantalla u otro de la sala
        bool alive = player.Alive, see = alive && !Game.I.Paused;
        Vector3 targetPos = player.transform.position;
        Vector3 toPlayer = targetPos - pos;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude, localDist = dist;
        if (slot >= 0 && Net.I != null && Net.I.InCompany)
        {
            foreach (var rp in Net.I.Players)
            {
                if (rp == null) continue;
                Vector3 d = rp.transform.position - pos;
                d.y = 0f;
                float m = d.magnitude;
                if (!see || m < dist - 1.5f) { alive = see = true; dist = m; toPlayer = d; targetPos = rp.transform.position; }
            }
        }
        float fromHome = Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(home.x, 0, home.z));

        if (hitStun > 0f)
        {
            hitStun -= dt;
            Move(knock * dt * 4f);
            knock = Vector3.Lerp(knock, Vector3.zero, dt * 8f);
            if (ai == AI.Wander) ai = AI.Chase;
            return;
        }

        timer -= dt;
        bool canSee = see && dist < aggroRange;
        switch (ai)
        {
            case AI.Wander:
                if (canSee) { ai = AI.Chase; break; }
                if (timer <= 0f)
                {
                    timer = 2f + Random.value * 3f;
                    var r = Random.insideUnitCircle * 8f;
                    wanderTarget = home + new Vector3(r.x, 0, r.y);
                }
                MoveTowards(wanderTarget, speed * 0.4f);
                break;

            case AI.Chase:
                if (!alive || fromHome > leash || dist > aggroRange * 1.8f)
                {
                    ai = AI.Wander;
                    hp = Mathf.Min(maxHp, hp + maxHp * 0.5f);
                    wanderTarget = home;
                    break;
                }
                Face(toPlayer);
                if (dist > attackRange * 0.85f) MoveTowards(targetPos, speed);
                else if (timer <= 0f)
                {
                    ai = AI.Windup;
                    timer = ranged ? 0.55f : 0.5f;
                    lungeDir = toPlayer.normalized;
                    flash = 0.6f;
                }
                break;

            case AI.Windup:
                Face(toPlayer);
                model.localScale = Vector3.one * (1f + (0.5f - timer) * 0.35f);
                if (timer <= 0f)
                {
                    model.localScale = Vector3.one;
                    if (monster != null) monster.Attack();
                    ai = AI.Attack;
                    AttackCount++;
                    timer = ranged ? 0.2f : 0.3f;
                    if (ranged)
                    {
                        Vector3 origin = transform.position + Vector3.up * 1.8f + lungeDir * 0.8f;
                        Vector3 aim = (targetPos + Vector3.up - origin).normalized;
                        Projectile.Spawn(origin, aim, 14f, damage, false, Color.Lerp(color, Color.red, 0.5f), 0.45f);
                        AudioFx.Play("shoot_enemy", 0.5f);
                    }
                }
                break;

            case AI.Attack:
                if (!ranged)
                {
                    Move(lungeDir * speed * 3.2f * dt);
                    if (localDist < 2.2f + radius * 0.3f)
                    {
                        player.Hurt(damage, transform.position);
                        timer = 0f;
                    }
                }
                if (timer <= 0f)
                {
                    ai = AI.Recover;
                    timer = 0.9f + Random.value * 0.6f;
                }
                break;

            case AI.Recover:
                if (ranged && dist < 6f) MoveTowards(transform.position - toPlayer, speed * 0.6f);
                if (timer <= 0f) ai = AI.Chase;
                break;
        }
        Animate(dt);
    }

    // ------------------------------------------------------------------ Marioneta (lo simula otro jugador)

    /// <summary>Estado que envía el dueño: dónde está, cuánta vida le queda, qué hace y cuántas veces ha atacado.</summary>
    public void NetState(int owner, Vector3 pos, float frac, int state, int attack)
    {
        if (ai == AI.Dead) return;
        bool first = !remote;
        remote = true;
        Owner = owner;
        LastNet = Time.unscaledTime;
        netPos = pos;
        hp = Mathf.Max(1f, maxHp * Mathf.Clamp01(frac));
        ai = (AI)Mathf.Clamp(state, 0, 4);
        if (first) { AttackCount = attack; hitStun = 0f; model.localScale = Vector3.one; }
        else if (attack != AttackCount) { AttackCount = attack; PuppetAttack(); }
    }

    /// <summary>Su dueño se fue: a partir de ahora se simula en esta pantalla.</summary>
    public void Release()
    {
        if (!remote) return;
        remote = false;
        lunge = 0f;
        if (ai == AI.Dead) return;
        ai = AI.Wander;
        timer = 0f;
        wanderTarget = home;
        model.localScale = Vector3.one;
    }

    /// <summary>Murió en la pantalla de su dueño: muere aquí también (con botín si estabas cerca).</summary>
    public void NetKill(bool withReward)
    {
        if (ai == AI.Dead) return;
        NetKilled = true;
        reward = withReward;
        hp = 0f;
        Die();
    }

    Vector3 NearestPlayerPos(Vector3 pos, Player player)
    {
        Vector3 best = player.transform.position;
        float bestD = player.Alive ? (best - pos).sqrMagnitude : float.MaxValue;
        if (Net.I != null)
            foreach (var rp in Net.I.Players)
            {
                if (rp == null) continue;
                float m = (rp.transform.position - pos).sqrMagnitude;
                if (m < bestD) { bestD = m; best = rp.transform.position; }
            }
        return best;
    }

    void PuppetUpdate(Player player, float dt)
    {
        hitStun = 0f;
        Vector3 pos = transform.position;
        Vector3 to = netPos - pos;
        to.y = 0f;
        float d = to.magnitude;
        if (d > 12f) pos = netPos;
        else if (d > 0.03f)
        {
            pos += to / d * Mathf.Min(d, Mathf.Max(speed * 1.2f, d * 7f) * dt);
            anim += dt * speed * 2.5f;
        }
        pos.y = World.Height(pos.x, pos.z);
        transform.position = pos;
        // Mira hacia donde va; en combate, hacia el jugador más cercano
        if (ai != AI.Wander)
        {
            Vector3 look = NearestPlayerPos(pos, player) - pos;
            look.y = 0f;
            Face(look);
        }
        else if (d > 0.3f) Face(to);
        if (ai == AI.Windup) flash = Mathf.Max(flash, 0.35f);
        if (lunge > 0f)
        {
            // Embestida: si te alcanza en esta pantalla, te hace daño aquí
            lunge -= dt;
            Vector3 lp = player.transform.position - pos;
            lp.y = 0f;
            if (player.Alive && lp.magnitude < 2.7f + radius * 0.3f) { player.Hurt(damage, pos); lunge = 0f; }
        }
    }

    void PuppetAttack()
    {
        if (monster != null) monster.Attack();
        var player = Player.I;
        if (player == null || Game.I.Paused) return;   // con un menú abierto no te pegan (igual que tus propios enemigos)
        if (ranged)
        {
            Vector3 target = NearestPlayerPos(transform.position, player);
            if ((target - transform.position).sqrMagnitude > attackRange * attackRange * 4f) return;
            Vector3 origin = transform.position + Vector3.up * 1.8f + transform.forward * 0.8f;
            Projectile.Spawn(origin, (target + Vector3.up - origin).normalized, 14f, damage, false, Color.Lerp(color, Color.red, 0.5f), 0.45f);
            AudioFx.Play("shoot_enemy", 0.5f);
        }
        else lunge = 0.45f;
    }

    void Face(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
    }

    void MoveTowards(Vector3 target, float spd)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.magnitude < 0.5f) return;
        Face(d);
        Move(d.normalized * spd * Time.deltaTime);
        anim += Time.deltaTime * spd * 2.5f;
    }

    void Move(Vector3 delta)
    {
        Vector3 p = transform.position + delta;
        if (World.IsDeepWater(p.x, p.z)) return;
        if (Obstructed(p, radius * 0.6f))
        {
            // Intentar deslizarse por el obstáculo en lugar de atravesarlo
            Vector3 alt = transform.position + new Vector3(delta.x, 0, 0);
            if (!Obstructed(alt, radius * 0.6f)) p = alt;
            else
            {
                alt = transform.position + new Vector3(0, 0, delta.z);
                if (Obstructed(alt, radius * 0.6f)) return;
                p = alt;
            }
        }
        p.y = World.Height(p.x, p.z);
        // Separación entre enemigos para que no se amontonen
        foreach (var u in All)
        {
            if (u == this || !u.Alive) continue;
            Vector3 d = p - u.transform.position;
            d.y = 0;
            float min = radius + u.radius;
            if (d.sqrMagnitude < min * min && d.sqrMagnitude > 0.0001f) p += d.normalized * (min - d.magnitude) * 0.5f;
        }
        p.y = World.Height(p.x, p.z);
        transform.position = p;
    }

    void Animate(float dt)
    {
        float t = Time.time;
        if (monster != null)
        {
            monster.Moving(ai == AI.Chase || ai == AI.Wander);
            if (kind == EnemyKind.Drone) model.localPosition = new Vector3(0, Mathf.Sin(t * 2.2f + home.x) * 0.3f, 0);
            return;
        }
        switch (kind)
        {
            case EnemyKind.Bug:
                for (int i = 0; i < legs.Length; i++)
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(anim * 3f + i * 1.7f) * 25f, Mathf.Sin(anim * 3f + i) * 20f, 0);
                model.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(anim * 3f)) * 0.08f, 0);
                break;
            case EnemyKind.Slime:
            {
                float b = Mathf.Abs(Mathf.Sin(anim * 1.6f + t * 2f));
                model.localScale = new Vector3(1f + (1 - b) * 0.15f, 0.85f + b * 0.3f, 1f + (1 - b) * 0.15f);
                model.localPosition = new Vector3(0, b * 0.4f, 0);
                break;
            }
            case EnemyKind.Drone:
            case EnemyKind.Wraith:
                model.localPosition = new Vector3(0, Mathf.Sin(t * 2.2f + home.x) * 0.3f, 0);
                break;
            case EnemyKind.Rockling:
                for (int i = 0; i < legs.Length; i++)
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(anim * 2f + i * Mathf.PI) * 30f, 0, 0);
                model.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(anim * 2f) * 5f);
                break;
        }
    }

    protected override void OnHit(float amount)
    {
        AudioFx.Play("hit", 0.6f);
        if (remote)
        {
            // Lo simula otro jugador: el golpe viaja a su dueño, que es quien decide cuándo muere
            if (EnemySync.I != null) EnemySync.I.Hurt(slot, amount / maxHp);
            if (hp <= 0f) hp = 1f;
            return;
        }
        if (ai == AI.Wander) ai = AI.Chase;
    }

    protected override void Die()
    {
        ai = AI.Dead;
        VFX.Burst(Center, color, 30, 8f, 0.6f, 0.7f, 0.5f);
        VFX.Burst(Center, new Color(1f, 0.85f, 0.3f), 12, 5f, 0.4f, 0.8f, -0.3f);
        VFX.Ring(transform.position, new Color(1f, 0.9f, 0.6f, 0.8f), 3f);
        AudioFx.Play("kill", 0.7f);
        if (slot >= 0 && !NetKilled && EnemySync.I != null) EnemySync.I.Died(slot);   // que muera en todas las pantallas
        if (reward) Game.I.OnEnemyKilled(this);
        Destroy(gameObject);
    }
}
