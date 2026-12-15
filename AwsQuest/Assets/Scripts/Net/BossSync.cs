using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Jefes en equipo: cuando un jugador pelea con un jefe, los demás de su sala lo ven en su arena y pueden unirse,
/// tengan el nivel que tengan y aunque ya lo hubieran derrotado. El jefe lo simula quien empezó la pelea (su dueño);
/// los demás ven una marioneta que copia su posición, su vida y sus ataques, y cuyos ataques sí les hacen daño.
/// Cada refuerzo sube la dificultad: +80 % de vida y +25 % de daño por jugador que se une. Los golpes de los
/// refuerzos viajan al dueño como fracción de la vida del jefe, ajustados al nivel del dueño para que un jugador
/// de nivel alto no lo derrita. Al caer, muere para todos: el dueño avanza su historia y los refuerzos cobran.
/// Viaja como eventos con código por el WebSocket del multijugador (42 estado, 43 ayuda y daño, 44 ataque, 45 final).
/// </summary>
public class BossSync : MonoBehaviour
{
    static BossSync inst;
    public static BossSync I
    {
        get
        {
            if (inst == null && Game.I != null) inst = Game.I.gameObject.AddComponent<BossSync>();
            return inst;
        }
    }

    public const int State = 42, Damage = 43, Attack = 44, End = 45;
    const float JoinRange = 75f, Stale = 4f;

    Boss shared;          // el jefe de otro jugador, visto aquí como marioneta
    int sharedIdx = -1, ownerRank;
    RemotePlayer owner;
    float sendIn, helpIn, pendingDamage;
    bool helped;          // ya le hiciste daño: cobras aunque caigas antes del final
    readonly Dictionary<RemotePlayer, float> helpers = new Dictionary<RemotePlayer, float>();
    readonly List<RemotePlayer> scratch = new List<RemotePlayer>();

    /// <summary>Estás dentro de la arena ayudando en la pelea de otro jugador.</summary>
    public bool Joined { get; private set; }
    public Boss Shared { get { return shared; } }
    public int Helpers { get { return helpers.Count; } }
    /// <summary>Mensajes enviados y recibidos (diagnóstico).</summary>
    public int Sent { get; private set; }
    public int Received { get; private set; }

    static string N(float v) { return Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture); }
    static bool Int(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }
    static int Rank { get { return EnemySync.I != null ? EnemySync.I.Rank : 999999; } }

    void Send(int code, string text)
    {
        Net.I.SendCode(code, text);
        Sent++;
    }

    // ------------------------------------------------------------------ Avisos desde el jefe y el juego

    /// <summary>El dueño lanza un ataque: las marionetas lo repiten en el mismo sitio.</summary>
    public void OwnerAttack(Boss b, int pattern, Vector3 target)
    {
        if (Net.I == null || !Net.I.InCompany) return;
        Send(Attack, Story.BossIndex(b.def.id) + "|" + pattern + "|" + N(target.x * 10f) + "|" + N(target.z * 10f));
    }

    /// <summary>La pelea del dueño terminó: el jefe cayó o se reinició.</summary>
    public void OwnerEnd(Boss b, bool defeated)
    {
        helpers.Clear();
        if (Net.I == null || !Net.I.InCompany) return;
        Send(End, Story.BossIndex(b.def.id) + "|" + (defeated ? 1 : 0));
    }

    /// <summary>A quién apunta el próximo ataque: casi siempre al dueño, a veces a uno de los refuerzos.</summary>
    public Vector3 PickTarget(Boss b, Vector3 own)
    {
        if (helpers.Count == 0 || Random.value > 0.45f) return own;
        Vector2 arena = b.def.arena;
        foreach (var kv in helpers)
        {
            if (kv.Key == null) continue;
            Vector3 p = kv.Key.transform.position;
            if (Vector2.Distance(new Vector2(p.x, p.z), arena) < b.def.arenaRadius + 6f && Random.value < 0.6f) return p;
        }
        return own;
    }

    /// <summary>Golpeaste a un jefe ajeno: el daño se acumula y viaja a su dueño.</summary>
    public void Hurt(Boss b, float fraction)
    {
        if (b != shared || fraction <= 0f) return;
        // Ajuste de nivel: cuenta como si pegaras con el nivel de quien empezó la pelea (si el tuyo es mayor)
        int mine = Game.I.save.level, theirs = owner != null ? owner.Level : mine;
        pendingDamage += fraction * Mathf.Min(1f, (12f + theirs * 3f) / (12f + mine * 3f));
    }

    // ------------------------------------------------------------------ Cada fotograma

    void Update()
    {
        var g = Game.I;
        if (g == null || g.player == null) return;
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        bool company = Net.I != null && Net.I.InCompany;

        // --- Refuerzo: ves el jefe de otro jugador
        if (shared != null)
        {
            if (!company || owner == null || now - shared.LastNet > Stale) Drop(true);
            else
            {
                Vector3 pp = g.player.transform.position;
                float d = Vector2.Distance(new Vector2(pp.x, pp.z), shared.def.arena);
                if (!Joined && g.player.Alive && d < shared.def.arenaRadius + 4f)
                {
                    Joined = true;
                    g.OnBossJoined(shared, owner.PlayerName);
                }
                else if (Joined && (d > shared.def.arenaRadius + 20f || !g.player.Alive))
                {
                    Joined = false;
                    g.OnBossLeft();
                    g.Toast(g.player.Alive ? "Te has alejado de la pelea." : "Has caído: vuelve a la arena para seguir ayudando.");
                }
                helpIn -= dt;
                if (Joined && helpIn <= 0f)
                {
                    helpIn = 0.4f;
                    if (pendingDamage > 0f) helped = true;
                    Send(Damage, sharedIdx + "|" + N(Mathf.Clamp01(pendingDamage) * 10000f) + "|" + g.save.level);
                    pendingDamage = 0f;
                }
            }
        }

        // --- Dueño: tu jefe, con otros jugadores en la sala
        var b = g.boss;
        if (b != null && !b.Puppet && b.engaged && company)
        {
            scratch.Clear();
            foreach (var kv in helpers) if (kv.Key == null || now - kv.Value > 3f) scratch.Add(kv.Key);
            foreach (var k in scratch) helpers.Remove(k);
            b.SetHelpers(helpers.Count);
            sendIn -= dt;
            if (sendIn <= 0f)
            {
                sendIn = 0.2f;
                Vector3 p = b.transform.position;
                Send(State, Story.BossIndex(b.def.id) + "|" + Rank + "|" + N(Mathf.Clamp01(b.hp / b.maxHp) * 1000f) + "|" + N(p.x * 10f) + "|" + N(p.z * 10f) + "|" +
                            N(b.transform.eulerAngles.y) + "|" + b.phase + "|" + helpers.Count);
            }
        }
        else if (helpers.Count > 0) helpers.Clear();
    }

    /// <summary>Deja de ver el jefe ajeno: si era también el de tu misión, vuelve a ser tuyo como al principio.</summary>
    void Drop(bool lost)
    {
        var g = Game.I;
        var b = shared;
        bool joined = Joined;
        shared = null;
        sharedIdx = -1;
        owner = null;
        Joined = false;
        helped = false;
        pendingDamage = 0f;
        if (b == null) return;
        if (joined)
        {
            g.OnBossLeft();
            if (lost) g.Toast("Quien empezó la pelea ya no está: " + b.def.name + " se retira.");
        }
        if (b.Reinforcement) Destroy(b.gameObject);
        else b.ReleasePuppet();
    }

    // ------------------------------------------------------------------ Recepción

    public void OnEvent(RemotePlayer from, int code, string msg)
    {
        var g = Game.I;
        if (g == null || g.player == null || from == null || string.IsNullOrEmpty(msg)) return;
        var p = msg.Split('|');
        int idx;
        if (!Int(p[0], out idx) || idx < 0 || idx >= Story.Bosses.Length) return;
        Received++;
        if (code == State) OnState(g, from, idx, p);
        else if (code == Damage) OnDamage(g, from, idx, p);
        else if (code == Attack)
        {
            int pattern, x, z;
            if (shared == null || idx != sharedIdx || from != owner || p.Length < 4 || !Int(p[1], out pattern) || !Int(p[2], out x) || !Int(p[3], out z)) return;
            shared.NetAttack(pattern, World.Ground(x / 10f, z / 10f));
        }
        else if (code == End)
        {
            int result;
            if (shared == null || idx != sharedIdx || from != owner || p.Length < 2 || !Int(p[1], out result)) return;
            if (result != 1) { bool was = Joined; Drop(false); if (was) g.Toast(from.PlayerName + " ha caído o se ha alejado: el jefe se recupera."); return; }
            var b = shared;
            bool joined = Joined || helped;
            helped = false;
            shared = null;
            sharedIdx = -1;
            owner = null;
            Joined = false;
            pendingDamage = 0f;
            if (b.Reinforcement)
            {
                if (joined) g.OnBossHelped(b.def, from.PlayerName);
                b.NetDie();
            }
            else if (joined)
            {
                // También era el jefe de tu misión y estabas peleando: cuenta como derrotado para ti
                g.OnBossDefeated(b);
                b.NetDie();
            }
            else b.ReleasePuppet();
        }
    }

    void OnState(Game g, RemotePlayer from, int idx, string[] p)
    {
        int rank, hp, x, z, rot, phase, count;
        if (p.Length < 8 || !Int(p[1], out rank) || !Int(p[2], out hp) || !Int(p[3], out x) || !Int(p[4], out z) || !Int(p[5], out rot) ||
            !Int(p[6], out phase) || !Int(p[7], out count)) return;
        if (shared != null && sharedIdx != idx) return;   // ya estás en otra pelea
        var def = Story.Bosses[idx];
        Vector3 me = g.player.transform.position;
        bool near = Vector2.Distance(new Vector2(me.x, me.z), def.arena) < JoinRange;
        if (shared == null)
        {
            if (!near || g.DungeonActive || g.CinematicActive || (Duel.I != null && Duel.I.Active)) return;
            var mine = g.boss != null && g.boss.def == def ? g.boss : null;
            if (mine != null)
            {
                // Los dos empezasteis la misma pelea: manda quien tenga el rango más bajo y el otro pasa a ayudarle
                bool fighting = mine.engaged && !mine.Puppet;
                if (fighting && Rank < rank) return;
                mine.BecomePuppet();
                shared = mine;
                Joined = fighting;
                helpers.Clear();
            }
            else
            {
                shared = Boss.Create(def, g.save.level);
                shared.Reinforcement = true;
                shared.BecomePuppet();
                Joined = false;
            }
            sharedIdx = idx;
            owner = from;
            ownerRank = rank;
            helped = false;
            pendingDamage = 0f;
            helpIn = 0f;
        }
        else if (from != owner)
        {
            if (rank >= ownerRank) return;
            owner = from;
            ownerRank = rank;
        }
        if (!near && !Joined) { Drop(false); return; }
        shared.NetState(hp / 1000f, World.Ground(x / 10f, z / 10f), rot, phase, count);
    }

    /// <summary>Un refuerzo avisa de que está en tu pelea y, si pegó, cuánto daño hizo.</summary>
    void OnDamage(Game g, RemotePlayer from, int idx, string[] p)
    {
        var b = g.boss;
        if (b == null || b.Puppet || !b.engaged || Story.BossIndex(b.def.id) != idx) return;
        bool isNew = !helpers.ContainsKey(from);
        helpers[from] = Time.unscaledTime;
        if (isNew)
        {
            b.SetHelpers(helpers.Count);
            AudioFx.Play("roar", 0.6f);
            g.ui.BigText("¡Refuerzos!", from.PlayerName + " se une a la lucha\n" + b.def.name + " se hace más fuerte: +" + Mathf.RoundToInt(helpers.Count * 80f) + " % de vida");
        }
        int v;
        if (p.Length > 1 && Int(p[1], out v) && v > 0) b.Hit(v / 10000f * b.BaseMaxHp, from.transform.position, 0f);
    }
}
