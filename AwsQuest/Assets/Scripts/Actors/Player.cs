using System.Collections.Generic;
using UnityEngine;

/// <summary>Cody controlado por el jugador: movimiento, combo cuerpo a cuerpo, esquiva, hechizos de servicios y combinaciones.</summary>
public class Player : MonoBehaviour
{
    public static Player I { get; private set; }

    public Cody rig;
    public Vector2 moveInput;
    public float hp, cap;
    public int ComboFinishers, Dodges, PotionsUsed, Jumps;
    public bool swimming, diving;
    /// <summary>En el suelo (o nadando) y altura del último apoyo: referencias para la cámara durante los saltos.</summary>
    public bool Grounded { get; private set; }
    public float GroundY { get; private set; }
    public float air = 10f;
    float bubbleT, rippleT;
    public bool sprinting;

    CharacterController cc;
    float verticalSpeed;
    int comboStep;
    float comboWindow, attackLock, dodgeTime, invuln, regenDelay, dustTimer;
    Vector3 dodgeDir;
    readonly float[] cooldowns = new float[6];
    string lastSpell = "";
    float lastSpellTime = -10f;
    float spreadTime, shieldHp, shieldTime;
    GameObject shieldFx;
    readonly List<Transform> orbs = new List<Transform>();
    float orbTime, orbTick;
    float hurtSound;

    SaveData S { get { return Game.I.save; } }
    public int Level { get { return S.level; } }
    public bool Alive { get { return hp > 0f; } }
    public bool Invulnerable { get { return invuln > 0f; } }
    public float ShieldFraction { get { return shieldTime > 0f ? 1f : 0f; } }

    // ------------------------------------------------------------------ Estadísticas
    public float MaxHp
    {
        get
        {
            float h = 100f + (S.level - 1) * 18f;
            foreach (var id in S.armors) { var a = Story.Armor(id); if (a != null) h += a.hp; }
            if (S.guild == "devops") h += 30f;
            h += Story.Class(S.playerClass).hp;
            h += Crafting.BonusHp(S);
            return Mathf.Max(60f, h);
        }
    }

    public float MaxCap { get { return 60f + (S.level - 1) * 4f + S.capacityBonus + Story.Class(S.playerClass).cap + Crafting.BonusCap(S); } }
    public Story.ClassDef Class { get { return Story.Class(S.playerClass); } }

    public float Defense
    {
        get
        {
            float d = 0f;
            foreach (var id in S.armors) { var a = Story.Armor(id); if (a != null) d += a.defense; }
            if (S.guild == "seguridad") d += 0.1f;
            d += Class.defense;
            d += Crafting.BonusDefense(S);
            return Mathf.Min(d, 0.65f);
        }
    }

    public float Speed
    {
        get
        {
            float s = 7.2f * (1f + Class.speed);
            foreach (var id in S.armors) { var a = Story.Armor(id); if (a != null) s *= 1f + a.speed; }
            return s;
        }
    }

    float Power
    {
        get
        {
            float p = 1f + (S.level - 1) * 0.12f;
            if (S.guild == "arquitectos") p *= 1.12f;
            return p * (1f + Class.power) * (1f + Crafting.BonusPower(S));
        }
    }

    // ------------------------------------------------------------------ Habilidad definitiva
    float ultCharge;
    public float Ultimate01 { get { return Mathf.Clamp01(ultCharge / 100f); } }
    public bool UltimateReady { get { return ultCharge >= 100f; } }
    public void ChargeUltimate(float amount) { ultCharge = Mathf.Min(100f, ultCharge + amount); }

    /// <summary>Despliegue Multi-Región: todas las regiones a la vez golpean alrededor de Cody.</summary>
    public void Ultimate()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || !UltimateReady || Game.I.Paused) return;
        ultCharge = 0f;
        invuln = 1.6f;
        rig.PlayEmote(4);
        Game.I.HitStop(0.12f);
        AudioFx.Play("combo", 1f);
        AudioFx.Play("slam", 1f);
        Color[] colors = { Story.S3Color, Story.EC2Color, Story.LambdaColor, Story.DynamoColor, Story.CloudFrontColor, Story.IAMColor };
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var p = transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 6f;
            VFX.Pillar(World.Ground(p.x, p.z), colors[i], 16f);
        }
        VFX.Ring(transform.position, new Color(1f, 0.85f, 0.4f), 15f, 0.7f);
        VFX.Ring(transform.position, new Color(0.7f, 0.5f, 1f), 10f, 0.5f);
        VFX.Burst(transform.position + Vector3.up * 2f, new Color(1f, 0.9f, 0.5f), 80, 16f, 0.9f, 1.2f, 0.3f);
        float dmg = (90f + S.level * 16f) * Power;
        foreach (var u in Unit.All.ToArray())
            if (u.Alive && Vector3.Distance(u.transform.position, transform.position) < 15f + u.radius) u.Hit(dmg, transform.position, 10f, true);
        Game.I.ui.BigText("¡Despliegue Multi-Región!", "Seis servicios atacan a la vez");
    }

    public float Cooldown01(int spell)
    {
        var def = Story.Spells[spell];
        return def.cooldown <= 0f ? 0f : Mathf.Clamp01(cooldowns[spell] / def.cooldown);
    }

    // ------------------------------------------------------------------ Creación

    public static Player Create(Vector3 pos)
    {
        var go = new GameObject("Cody");
        go.transform.position = pos;
        var p = go.AddComponent<Player>();
        p.cc = go.AddComponent<CharacterController>();
        p.cc.height = 2.2f;
        p.cc.radius = 0.6f;
        p.cc.center = new Vector3(0, 1.1f, 0);
        p.cc.slopeLimit = 55f;
        p.cc.stepOffset = 0.6f;
        p.rig = Cody.Build(go.transform, Story.AwsOrange);
        var shadow = Geo.Mesh(Geo.FlatQuad, go.transform, "Sombra", new Vector3(0, 0.08f, 0), Vector3.one * 1.8f,
                              Mat.DecalInstance(new Color(0, 0, 0, 0.35f), Mat.SoftDot));
        shadow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        I = p;
        return p;
    }

    public void ResetStats()
    {
        hp = MaxHp;
        cap = MaxCap;
        if (rig != null) { rig.SetArmor(S.armors); rig.SetWeapon(S.weapon); }
    }

    public void Teleport(Vector3 pos)
    {
        cc.enabled = false;
        transform.position = pos + Vector3.up * 0.3f;
        cc.enabled = true;
        verticalSpeed = 0f;
        Grounded = true;
        GroundY = transform.position.y;
    }

    // ------------------------------------------------------------------ Bucle

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < cooldowns.Length; i++) cooldowns[i] = Mathf.Max(0f, cooldowns[i] - dt);
        comboWindow -= dt;
        attackLock -= dt;
        invuln -= dt;
        spreadTime -= dt;
        hurtSound -= dt;
        regenDelay -= dt;

        if (!Alive) { Gravity(dt); return; }

        // Capacidad (maná) y vida se regeneran fuera de combate
        cap = Mathf.Min(MaxCap, cap + dt * (S.guild == "arquitectos" ? 7f : 5.5f) * (1f + Class.regen));
        if (regenDelay <= 0f) hp = Mathf.Min(MaxHp, hp + dt * MaxHp * 0.008f);

        UpdateShield(dt);
        UpdateOrbs(dt);

        Vector3 move = Vector3.zero;
        bool canMove = !Game.I.Paused && !Game.I.InDialogue && !Game.I.CinematicActive;
        seqTimer -= dt;
        if (flyKick > 0f)
        {
            flyKick -= dt;
            move = transform.forward * 18f;
            verticalSpeed = Mathf.Min(verticalSpeed, -3f);
            if (flyKick <= 0f || cc.isGrounded)
            {
                flyKick = 0f;
                VFX.Ring(transform.position, new Color(1f, 0.85f, 0.5f), 4f, 0.35f);
                VFX.Dust(transform.position, 12);
                MeleeHit(3.5f, (12f + S.level * 3f) * Power * 1.2f, -1f, 6f);
            }
        }
        else if (dodgeTime > 0f)
        {
            dodgeTime -= dt;
            move = dodgeDir * 16f;
        }
        else if (canMove && attackLock <= 0f)
        {
            Vector2 input = Vector2.ClampMagnitude(moveInput, 1f);
            Vector3 fwd = Game.I != null && Game.I.cam != null ? Game.I.cam.Forward : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            bool running = sprinting && input.magnitude > 0.4f;
            move = (fwd * input.y + right * input.x) * Speed * (running ? 1.6f : 1f);
            if (running)
            {
                cap -= dt * 12f;
                if (cap <= 1f) { cap = 0f; sprinting = false; Game.I.Toast("Sin capacidad para correr"); }
                dustTimer -= dt * 2f;
            }
            if (move.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), dt * 14f);
                if (rig.state == Cody.State.Emote) rig.StopEmote();
                dustTimer -= dt * input.magnitude;
                if (dustTimer <= 0f) { dustTimer = 0.25f; VFX.Dust(transform.position, 2); }
            }
            rig.SetMove(input.magnitude * (sprinting ? 1f : 0.8f));
        }
        else rig.SetMove(0f);

        // Nadar y bucear en el lago
        Vector3 here = transform.position;
        swimming = World.Height(here.x, here.z) < -1.3f;
        if (swimming)
        {
            move *= diving ? 0.75f : 0.65f;
            float bed = World.Height(here.x, here.z) + 0.7f;
            float targetY = diving ? Mathf.Max(bed, World.WaterLevel - 5.5f) : World.WaterLevel - 1.05f;
            verticalSpeed = Mathf.Clamp((targetY - here.y) * 3f, -6f, 6f);
            if (diving)
            {
                air -= dt;
                bubbleT -= dt;
                if (bubbleT <= 0f) { bubbleT = 0.35f; VFX.Burst(here + Vector3.up * 1.4f, new Color(0.8f, 0.95f, 1f, 0.8f), 3, 1.5f, 0.15f, 1.2f, -3f); }
                if (air <= 0f) { diving = false; Game.I.Toast("¡Sin aire! Cody sube a respirar"); }
            }
            else
            {
                air = Mathf.Min(10f, air + dt * 3f);
                if (move.sqrMagnitude > 1f)
                {
                    rippleT -= dt;
                    if (rippleT <= 0f) { rippleT = 0.45f; VFX.Ring(new Vector3(here.x, World.WaterLevel + 0.05f, here.z), new Color(0.85f, 0.95f, 1f, 0.6f), 1.6f, 0.5f); }
                }
            }
        }
        else { diving = false; air = 10f; Gravity(dt); }
        rig.SetSwim(swimming, diving);
        rig.SetAir(!swimming && !cc.isGrounded && verticalSpeed > -6f && verticalSpeed != -2f);
        cc.Move((move + Vector3.up * verticalSpeed) * dt);
        Grounded = cc.isGrounded || swimming;
        if (Grounded) GroundY = transform.position.y;

        // Red de seguridad: nunca por debajo del terreno
        float ground = World.Height(transform.position.x, transform.position.z);
        if (transform.position.y < ground - 1f) Teleport(new Vector3(transform.position.x, ground + 0.5f, transform.position.z));
    }

    void Gravity(float dt)
    {
        if (cc.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        else verticalSpeed -= 30f * dt;
    }

    // ------------------------------------------------------------------ Combate cuerpo a cuerpo

    void FaceTarget(float range)
    {
        var t = Unit.Nearest(transform.position, range);
        if (t == null) return;
        Vector3 d = t.transform.position - transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
    }

    // ------------------------------------------------------------------ Patadas y combos de golpes + patadas
    string seq = "";
    float seqTimer, flyKick;
    public int Kicks, SpecialCombos;

    bool MeleeHit(float reach, float dmg, float frontDot, float knock)
    {
        bool any = false;
        foreach (var u in Unit.All.ToArray())
        {
            if (!u.Alive) continue;
            Vector3 d = u.transform.position - transform.position;
            d.y = 0;
            float dist = d.magnitude - u.radius;
            if (dist < reach && (Vector3.Dot(d.normalized, transform.forward) > frontDot || dist < 0.8f))
            {
                bool crit = Random.value < 0.15f + Class.crit;
                u.Hit(dmg * (crit ? 1.8f : 1f), transform.position, knock, crit);
                any = true;
            }
        }
        return any;
    }

    void Remember(char c)
    {
        seq = (seqTimer > 0f ? seq : "") + c;
        if (seq.Length > 3) seq = seq.Substring(seq.Length - 3);
        seqTimer = 1.1f;
        if (seq.Length < 3) return;
        string name = null;
        float baseDmg = (12f + S.level * 3f) * Power;
        Vector3 center = transform.position + Vector3.up * 1.1f;
        switch (seq)
        {
            case "GGP":
                name = "¡Ráfaga Lambda!";
                MeleeHit(4.2f, baseDmg * 2.4f, -1f, 8f);
                for (int i = 0; i < 3; i++) VFX.Slash(center, transform.rotation * Quaternion.Euler(0, i * 120f, 0), 4f, Story.LambdaColor);
                VFX.Ring(transform.position, Story.LambdaColor, 5f, 0.4f);
                break;
            case "PPG":
                name = "¡Uppercut de Instancia!";
                MeleeHit(3.4f, baseDmg * 2.2f, 0.2f, 10f);
                VFX.Pillar(transform.position + transform.forward * 2f, Story.EC2Color, 6f);
                break;
            case "GPG":
                name = "¡Golpe Serverless!";
                MeleeHit(3.2f, baseDmg * 2f, 0.2f, 6f);
                var near = Unit.Nearest(transform.position, 12f);
                if (near != null) { VFX.Lightning(center, near.Center, Story.LambdaColor, 0.6f); near.Hit(baseDmg * 1.2f, transform.position, 2f); }
                break;
            case "PPP":
                name = "¡Patada Auto Scaling!";
                MeleeHit(5f, baseDmg * 2.6f, -1f, 9f);
                VFX.Ring(transform.position, Story.AwsOrange, 6f, 0.5f);
                VFX.Burst(transform.position + Vector3.up * 0.5f, Story.AwsOrange, 30, 9f, 0.5f, 0.6f);
                break;
        }
        if (name == null) return;
        seq = "";
        SpecialCombos++;
        AudioFx.Play("slam", 0.7f);
        Game.I.HitStop(0.09f);
        ChargeUltimate(10f);
        VFX.Number(transform.position + Vector3.up * 3.8f, name, new Color(1f, 0.85f, 0.3f), 0.085f);
    }

    System.Collections.IEnumerator Echo(float dmg, float reach)
    {
        yield return new WaitForSeconds(0.35f);
        VFX.Slash(transform.position + Vector3.up * 1.1f, transform.rotation, 3.8f, new Color(1f, 0.75f, 0.3f));
        MeleeHit(reach + 0.5f, dmg, -1f, 4f);
    }

    /// <summary>Patada: en el suelo se encadena con los golpes; en el aire es una patada voladora.</summary>
    public void Kick()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || attackLock > 0f || dodgeTime > 0f || flyKick > 0f || Game.I.Paused) return;
        Kicks++;
        FaceTarget(8f);
        bool inAir = !cc.isGrounded && verticalSpeed != -2f;
        float dmg = (12f + S.level * 3f) * Power;
        if (inAir)
        {
            // Patada voladora: se lanza hacia delante y golpea todo a su paso
            flyKick = 0.38f;
            attackLock = 0.45f;
            invuln = 0.3f;
            rig.PlayAttack(4);
            AudioFx.Play("dodge", 0.8f);
            bool hit = MeleeHit(5.5f, dmg * 2.6f, 0.3f, 10f);
            VFX.Slash(transform.position + Vector3.up * 0.8f + transform.forward, transform.rotation * Quaternion.Euler(0, 0, 90), 3.5f, Story.AwsOrange);
            if (hit) { Game.I.HitStop(0.07f); ChargeUltimate(6f); }
            VFX.Number(transform.position + Vector3.up * 3f, "¡Patada voladora!", new Color(1f, 0.8f, 0.3f), 0.13f);
            return;
        }
        attackLock = 0.32f;
        comboWindow = 0.8f;
        rig.PlayAttack(3);
        AudioFx.Play("swing", 0.8f);
        bool any = MeleeHit(3.1f, dmg * 1.3f, 0.2f, 5f);
        VFX.Slash(transform.position + Vector3.up * 0.6f + transform.forward * 0.5f, transform.rotation * Quaternion.Euler(0, 0, 70), 2.8f, Story.Class(S.playerClass).color + new Color(0.3f, 0.3f, 0.3f));
        if (any) { ChargeUltimate(4f); Game.I.HitStop(0.045f); }
        Remember('P');
    }

    public void Attack()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || attackLock > 0f || dodgeTime > 0f || Game.I.Paused) return;
        var wpn = Weapons.Get(S.weapon);
        comboStep = comboWindow > 0f ? (comboStep + 1) % 3 : 0;
        comboWindow = 0.8f;
        attackLock = (comboStep == 2 ? 0.42f : 0.26f) / wpn.speed;
        FaceTarget(6f);
        rig.PlayAttack(comboStep);
        AudioFx.Play(comboStep == 2 ? "spin" : "swing", 0.7f);

        float reach = (comboStep == 2 ? 3.4f : 2.8f) + wpn.reach;
        float dmg = (12f + S.level * 3f) * (comboStep == 2 ? 1.8f : comboStep == 1 ? 1.2f : 1f) * wpn.damage;
        if (wpn.id == "autoscaling") dmg *= 1f + comboStep * 0.2f;
        bool any = false;
        foreach (var u in Unit.All.ToArray())
        {
            if (!u.Alive) continue;
            Vector3 d = u.transform.position - transform.position;
            d.y = 0;
            float dist = d.magnitude - u.radius;
            bool inFront = Vector3.Dot(d.normalized, transform.forward) > (comboStep == 2 ? -1f : 0.2f);
            if (dist < reach && (inFront || dist < 0.8f))
            {
                bool crit = Random.value < 0.15f + Class.crit + wpn.crit;
                float melee = S.playerClass == "vibecoder" ? 1.2f : 1f;
                if (wpn.id == "glacier") u.Freeze(0.6f);
                u.Hit(dmg * melee * (crit ? 1.8f : 1f), transform.position, comboStep == 2 ? 7f : 3f, crit);
                any = true;
            }
        }
        // Estelas de corte de cada golpe del combo
        Vector3 center = transform.position + Vector3.up * 1.1f;
        Color slashColor = Story.Class(S.playerClass).color + new Color(0.35f, 0.35f, 0.35f);
        if (comboStep == 0) VFX.Slash(center + transform.forward * 0.4f, transform.rotation * Quaternion.Euler(0, 0, 20), 2.8f, slashColor);
        else if (comboStep == 1) VFX.Slash(center + transform.forward * 0.6f, transform.rotation * Quaternion.Euler(0, 180, -25), 2.6f, slashColor);
        else
        {
            VFX.Slash(center, transform.rotation, 3.6f, slashColor);
            VFX.Slash(center, transform.rotation * Quaternion.Euler(0, 180, 0), 3.6f, slashColor);
        }
        if (any)
        {
            ChargeUltimate(comboStep == 2 ? 6f : 3.5f);
            Game.I.HitStop(comboStep == 2 ? 0.07f : 0.04f);
        }
        if (comboStep == 2) VFX.Ring(transform.position, new Color(1f, 0.9f, 0.6f, 0.8f), 3.4f, 0.3f);
        if (comboStep == 2 && any) ComboFinishers++;
        // Efectos especiales de las armas
        if (comboStep == 2 && wpn.id == "lambda")
        {
            var near = Unit.Nearest(transform.position, 12f);
            if (near != null) { VFX.Lightning(transform.position + Vector3.up * 1.5f, near.Center, Story.LambdaColor, 0.5f); near.Hit(dmg * 0.6f, transform.position, 2f); }
        }
        if (comboStep == 2 && wpn.id == "ec2") { VFX.Ring(transform.position, Story.EC2Color, 4.5f, 0.4f); MeleeHit(4.5f, dmg * 0.5f, -1f, 6f); }
        if (comboStep == 2 && wpn.id == "bedrock") StartCoroutine(Echo(dmg * 0.7f, reach));
        Remember('G');
    }

    public void Dodge()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || dodgeTime > 0f || Game.I.Paused) return;
        Vector2 input = moveInput;
        var cam = CameraRig.Cam;
        Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        dodgeDir = input.sqrMagnitude > 0.05f ? (fwd * input.y + right * input.x).normalized : -transform.forward;
        if (input.sqrMagnitude > 0.05f) transform.rotation = Quaternion.LookRotation(dodgeDir);
        dodgeTime = 0.32f;
        Dodges++;
        invuln = 0.45f;
        attackLock = 0f;
        rig.PlayDodge();
        VFX.Dust(transform.position, 10);
        AudioFx.Play("dodge", 0.6f);
    }

    /// <summary>Salto (A en el mando, Espacio en el teclado o el botón de salto).</summary>
    public void Jump()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || Game.I.Paused || dodgeTime > 0f) return;
        if (swimming)
        {
            // En el agua, saltar alterna entre bucear y subir a la superficie
            diving = !diving && air > 1f;
            if (diving) { air = Mathf.Max(air, 3f); Game.I.OnDive(); }
            VFX.Burst(transform.position + Vector3.up, new Color(0.7f, 0.9f, 1f), 14, 4f, 0.3f, 0.6f, 6f);
            AudioFx.Play("dodge", 0.5f);
            return;
        }
        if (!cc.isGrounded) return;
        verticalSpeed = 11.5f;
        Jumps++;
        VFX.Dust(transform.position, 6);
        AudioFx.Play("dodge", 0.35f);
    }

    /// <summary>Correr: más velocidad a cambio de capacidad.</summary>
    public void ToggleSprint()
    {
        if (!Alive) return;
        sprinting = !sprinting && cap > 5f;
        AudioFx.Play("click", 0.4f);
    }

    public void UsePotion()
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || S.potions <= 0 || hp >= MaxHp) return;
        S.potions--;
        PotionsUsed++;
        hp = Mathf.Min(MaxHp, hp + 45f + S.level * 4f);
        VFX.Pillar(transform.position, new Color(0.4f, 1f, 0.6f), 5f);
        AudioFx.Play("heal", 0.8f);
        Game.I.Toast("Snapshot EBS restaurado: +vida");
        // En equipo, el Snapshot también cura a los compañeros que estén cerca
        if (Net.I != null && Net.I.NearbyTeammate(transform.position, 16f) != null) Net.I.SendCode(11);
    }

    /// <summary>Curación recibida de un compañero (fracción de la vida máxima).</summary>
    public void HealBy(float fraction)
    {
        if (!Alive) return;
        hp = Mathf.Min(MaxHp, hp + MaxHp * fraction);
        VFX.Pillar(transform.position, new Color(0.4f, 1f, 0.6f), 5f);
        AudioFx.Play("heal", 0.8f);
    }

    // ------------------------------------------------------------------ Hechizos

    public bool SpellUnlocked(int i) { return (S.spells & (1 << i)) != 0; }

    public void Cast(int spell)
    {
        if (Game.I != null && Game.I.cam != null) Game.I.cam.Quiet();   // la cámara no gira sola durante las acciones
        if (!Alive || Game.I.Paused || !SpellUnlocked(spell) || cooldowns[spell] > 0f || dodgeTime > 0f) return;
        var def = Story.Spells[spell];
        if (spell == 0 && S.ammo <= 0)
        {
            Game.I.Toast("¡Sin Objetos S3! Abre cofres o compra munición.");
            AudioFx.Play("error", 0.6f);
            cooldowns[0] = 0.4f;
            return;
        }
        if (cap < def.cost)
        {
            Game.I.Toast("Capacidad insuficiente");
            AudioFx.Play("error", 0.6f);
            return;
        }
        cap -= def.cost;
        cooldowns[spell] = def.cooldown * (1f - Class.cooldown);

        // ¿Combinación?
        ComboDef combo = null;
        if (Time.time - lastSpellTime < 3f)
            foreach (var c in Story.Combos)
                if (c.first == lastSpell && c.second == def.id) combo = c;
        lastSpell = def.id;
        lastSpellTime = Time.time;
        if (combo != null)
        {
            lastSpell = "";
            Game.I.OnCombo(combo);
        }

        if (spell != 0) rig.PlayCast();
        ChargeUltimate(4f);
        float power = Power;
        switch (def.id)
        {
            case "s3": CastS3(power); break;
            case "lambda": CastLambda(power, combo); break;
            case "ec2": CastEC2(power, combo); break;
            case "dynamo": CastDynamo(power, combo); break;
            case "cloudfront": CastCloudFront(power); break;
            case "iam": CastIAM(power); break;
        }
        if (combo != null && combo.second == "s3") spreadTime = 6f;
        Game.I.OnSpellCast(def.id);
    }

    void CastS3(float power)
    {
        S.ammo--;
        FaceTarget(25f);
        Vector3 origin = transform.position + Vector3.up * 1.6f + transform.forward * 1f;
        var target = Unit.Nearest(transform.position, 25f);
        Vector3 aim = target != null ? (target.Center - origin).normalized : transform.forward;
        int shots = spreadTime > 0f ? 5 : 1;
        for (int i = 0; i < shots; i++)
        {
            float a = shots == 1 ? 0f : (i - 2) * 9f;
            var p = Projectile.Spawn(origin, Quaternion.Euler(0, a, 0) * aim, 32f, (14f + S.level * 2.5f) * power, true,
                                     Story.S3Color + new Color(0.2f, 0.3f, 0.2f), 0.55f, "cube");
            p.life = 1.4f;
        }
        rig.PlayAttack(0);
        AudioFx.Play("shoot", 0.6f);
    }

    void CastLambda(float power, ComboDef combo)
    {
        var target = Unit.Nearest(transform.position, 22f);
        Vector3 from = transform.position + Vector3.up * 2.2f;
        float dmg = (26f + S.level * 5f) * power;
        AudioFx.Play("zap", 0.8f);
        if (target == null)
        {
            VFX.Lightning(from, from + transform.forward * 10f, Story.LambdaColor);
            return;
        }
        FaceTarget(22f);
        int chains = 0;
        float mult = 1f;
        if (S.playerClass == "backend") chains = 1;
        if (combo != null && combo.first == "s3") { chains = 4; mult = 2f; }
        if (combo != null && combo.first == "dynamo") { chains = 12; mult = 1.5f; }
        var hit = new HashSet<Unit>();
        Unit current = target;
        Vector3 start = from;
        for (int i = 0; i <= chains && current != null; i++)
        {
            VFX.Lightning(start, current.Center, Story.LambdaColor + new Color(0, 0.2f, 0.4f));
            hit.Add(current);
            bool crit = Random.value < 0.2f;
            current.Hit(dmg * mult * (crit ? 1.8f : 1f), transform.position, 2f, crit);
            start = current.Center;
            Unit next = null;
            float best = 18f;
            foreach (var u in Unit.All)
            {
                if (!u.Alive || hit.Contains(u)) continue;
                float d = Vector3.Distance(start, u.Center);
                if (d < best) { best = d; next = u; }
            }
            current = next;
        }
    }

    void CastEC2(float power, ComboDef combo)
    {
        float mult = combo != null && combo.first == "iam" ? 3f : 1f;
        Vector3 center = transform.position + transform.forward * 2.5f;
        var hammer = new GameObject("Instancia EC2");
        hammer.transform.position = center + Vector3.up * 12f;
        Geo.Box(hammer.transform, Vector3.zero, new Vector3(3.2f, 2.2f, 3.2f), Mat.Toon(Story.EC2Color, 0, Story.EC2Color * 0.4f));
        Geo.Box(hammer.transform, new Vector3(0, 0, 1.62f), new Vector3(2.2f, 0.3f, 0.05f), Mat.Toon(new Color(0.2f, 1f, 0.4f), 0, new Color(0.1f, 0.8f, 0.3f)));
        Geo.Label(hammer.transform, "EC2", new Vector3(0, 1.8f, 0), 0.1f, Color.white);
        VFX.Glow(hammer.transform, new Color(1f, 0.6f, 0.2f, 0.6f), 6f);
        var fall = hammer.AddComponent<Falling>();
        fall.target = World.Height(center.x, center.z) + 1.1f;
        fall.onLand = () =>
        {
            float dmg = (42f + S.level * 7f) * power * mult;
            foreach (var u in Unit.All.ToArray())
                if (u.Alive && Vector3.Distance(u.transform.position, center) < 6.5f + u.radius)
                    u.Hit(dmg, center, 8f, mult > 1f);
            VFX.Burst(center + Vector3.up, Story.EC2Color, 40, 12f, 0.8f, 0.7f, 0.5f);
            VFX.Ring(center, new Color(1f, 0.6f, 0.2f, 0.9f), 7f, 0.5f);
            Game.I.HitStop(0.06f);
            AudioFx.Play("slam", 1f);
            if (mult > 1f)
            {
                hp = Mathf.Min(MaxHp, hp + MaxHp * 0.25f);
                VFX.Pillar(transform.position, new Color(0.4f, 1f, 0.6f), 5f);
            }
        };
        AudioFx.Play("summon", 0.6f);
    }

    void CastDynamo(float power, ComboDef combo)
    {
        foreach (var o in orbs) if (o != null) Destroy(o.gameObject);
        orbs.Clear();
        int count = combo != null && combo.first == "ec2" ? 12 : 6;
        for (int i = 0; i < count; i++)
        {
            var o = new GameObject("Partición").transform;
            Geo.Ball(o, Vector3.zero, Vector3.one * 0.6f, Mat.Toon(Color.white, 0, Story.DynamoColor));
            VFX.Glow(o, new Color(0.4f, 0.6f, 1f, 0.8f), 2.2f);
            VFX.Trail(o.gameObject, Story.DynamoColor, 0.4f, 0.2f);
            orbs.Add(o);
        }
        orbTime = 6f;
        orbTick = 0f;
        AudioFx.Play("magic", 0.7f);
    }

    void UpdateOrbs(float dt)
    {
        if (orbs.Count == 0) return;
        orbTime -= dt;
        orbTick -= dt;
        float t = Time.time * 4f;
        float r = 3.2f;
        for (int i = 0; i < orbs.Count; i++)
        {
            float a = t + i * Mathf.PI * 2f / orbs.Count;
            if (orbs[i] != null)
                orbs[i].position = transform.position + new Vector3(Mathf.Cos(a) * r, 1.3f + Mathf.Sin(t * 2f + i) * 0.3f, Mathf.Sin(a) * r);
        }
        if (orbTick <= 0f)
        {
            orbTick = 0.35f;
            float dmg = (8f + S.level * 2f) * Power;
            foreach (var u in Unit.All.ToArray())
            {
                if (!u.Alive) continue;
                foreach (var o in orbs)
                    if (o != null && Vector3.Distance(o.position, u.Center) < u.radius + 1f) { u.Hit(dmg, transform.position, 1f); break; }
            }
        }
        if (orbTime <= 0f)
        {
            foreach (var o in orbs) if (o != null) { VFX.Burst(o.position, Story.DynamoColor, 8, 4f, 0.4f, 0.4f); Destroy(o.gameObject); }
            orbs.Clear();
        }
    }

    void CastCloudFront(float power)
    {
        var target = Unit.Nearest(transform.position, 14f);
        Vector3 dir = transform.forward;
        float dist = 12f;
        if (target != null)
        {
            Vector3 d = target.transform.position - transform.position;
            d.y = 0;
            dir = d.normalized;
            dist = Mathf.Max(0f, d.magnitude - target.radius - 1.5f);
        }
        else if (moveInput.sqrMagnitude > 0.05f)
        {
            var cam = CameraRig.Cam;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            dir = (fwd * moveInput.y + Vector3.Cross(Vector3.up, fwd) * moveInput.x).normalized;
        }
        Vector3 start = transform.position;
        Vector3 end = start;
        for (float s = 1f; s <= dist; s += 1f)
        {
            Vector3 p = start + dir * s;
            if (World.IsDeepWater(p.x, p.z) || Physics.CheckSphere(World.Ground(p.x, p.z) + Vector3.up * 1.2f, 0.5f, ~0, QueryTriggerInteraction.Ignore)) break;
            end = p;
        }
        VFX.Burst(start + Vector3.up, Story.CloudFrontColor, 20, 6f, 0.5f, 0.5f);
        Teleport(World.Ground(end.x, end.z));
        transform.rotation = Quaternion.LookRotation(dir);
        invuln = 0.4f;
        VFX.Burst(transform.position + Vector3.up, Story.CloudFrontColor, 30, 8f, 0.6f, 0.6f);
        VFX.Ring(transform.position, new Color(0.8f, 0.5f, 1f, 0.9f), 4.5f);
        float dmg = (22f + S.level * 4f) * power;
        foreach (var u in Unit.All.ToArray())
            if (u.Alive && Vector3.Distance(u.transform.position, transform.position) < 4.5f + u.radius) u.Hit(dmg, transform.position, 5f);
        AudioFx.Play("blink", 0.8f);
    }

    void CastIAM(float power)
    {
        shieldHp = (60f + S.level * 9f) * power * (S.playerClass == "seguridad" ? 2f : 1f);
        shieldTime = 6f;
        if (shieldFx == null)
        {
            shieldFx = Geo.Mesh(Geo.Primitive(PrimitiveType.Sphere), transform, "Escudo IAM", new Vector3(0, 1.2f, 0), Vector3.one * 3.2f,
                                Mat.FXInstance(new Color(1f, 0.3f, 0.35f, 0.35f), Mat.Ring));
            shieldFx.AddComponent<Spinner>().speed = new Vector3(0, 90, 0);
        }
        shieldFx.SetActive(true);
        VFX.Ring(transform.position, new Color(1f, 0.3f, 0.35f, 0.9f), 4f);
        AudioFx.Play("shield", 0.8f);
    }

    void UpdateShield(float dt)
    {
        if (shieldTime <= 0f) return;
        shieldTime -= dt;
        if (shieldTime <= 0f || shieldHp <= 0f)
        {
            shieldTime = 0f;
            if (shieldFx != null) shieldFx.SetActive(false);
        }
    }

    // ------------------------------------------------------------------ Recibir daño

    /// <summary>Golpe de otro jugador en un duelo: sacude y empuja, pero no quita vida real. Falso si lo esquivaste rodando.</summary>
    public bool DuelHit(Vector3 from)
    {
        if (invuln > 0f) return false;
        rig.PlayHurt();
        CameraRig.Shake(0.1f);
        if (hurtSound <= 0f) { AudioFx.Play("hurt", 0.7f); hurtSound = 0.2f; }
        VFX.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.4f), 8, 5f, 0.35f, 0.35f);
        Vector3 push = transform.position - from;
        push.y = 0;
        if (push.sqrMagnitude > 0.01f) cc.Move(push.normalized * 0.5f);
        return true;
    }

    public void Hurt(float amount, Vector3 from)
    {
        if (!Alive || invuln > 0f || Game.I.Paused) return;
        amount *= 1f - Defense;
        if (shieldTime > 0f)
        {
            float absorbed = Mathf.Min(shieldHp, amount);
            shieldHp -= absorbed;
            amount -= absorbed;
            VFX.Number(transform.position + Vector3.up * 2.6f, "Deny", new Color(1f, 0.4f, 0.4f), 0.1f);
            if (amount <= 0f) return;
        }
        amount = Mathf.Round(amount);
        hp -= amount;
        regenDelay = 6f;
        invuln = 0.35f;
        rig.PlayHurt();
        VFX.Number(transform.position + Vector3.up * 2.6f, "-" + amount, new Color(1f, 0.35f, 0.3f), 0.12f);
        CameraRig.Shake(0.1f);
        Game.I.OnPlayerHurt();
        if (hurtSound <= 0f) { AudioFx.Play("hurt", 0.7f); hurtSound = 0.2f; }
        Vector3 push = transform.position - from;
        push.y = 0;
        if (push.sqrMagnitude > 0.01f) cc.Move(push.normalized * 0.6f);

        if (hp <= 0f)
        {
            if (S.armors.Contains("multiaz") && S.multiAzCharged)
            {
                S.multiAzCharged = false;
                hp = MaxHp * 0.5f;
                invuln = 2f;
                VFX.Pillar(transform.position, new Color(1f, 0.9f, 0.4f), 10f);
                Game.I.Toast("¡Multi-AZ! Otra zona de disponibilidad te levanta.");
                AudioFx.Play("heal", 1f);
                return;
            }
            hp = 0f;
            rig.SetDown(true);
            foreach (var o in orbs) if (o != null) Destroy(o.gameObject);
            orbs.Clear();
            Game.I.OnPlayerDown();
        }
    }

    public void Revive(Vector3 at)
    {
        Teleport(at);
        rig.SetDown(false);
        ResetStats();
        invuln = 2f;
        VFX.Pillar(transform.position, new Color(0.5f, 0.8f, 1f), 8f);
    }

    public void Emote(int id)
    {
        if (!Alive || rig.Busy) return;
        rig.PlayEmote(id);
        if (id == 3) AudioFx.Play("idea", 0.8f);
        else if (id == 4) AudioFx.Play("levelup", 0.5f);
        Game.I.OnEmote(id);
    }
}

/// <summary>Objeto que cae y llama a una función al tocar el suelo (Martillo de Instancia).</summary>
public class Falling : MonoBehaviour
{
    public float target, speed = 40f;
    public System.Action onLand;
    bool landed;
    float after;

    void Update()
    {
        if (landed)
        {
            after += Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Max(0f, 1f - after * 2f);
            if (after > 0.5f) Destroy(gameObject);
            return;
        }
        var p = transform.position;
        p.y -= speed * Time.deltaTime;
        if (p.y <= target)
        {
            p.y = target;
            landed = true;
            if (onLand != null) onLand();
        }
        transform.position = p;
    }
}
