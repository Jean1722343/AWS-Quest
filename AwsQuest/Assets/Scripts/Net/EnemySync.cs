using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// Enemigos compartidos: los jugadores de una sala ven a los mismos enemigos en el mismo sitio, con la misma vida,
/// atacando y muriendo a la vez. No hay servidor de juego: cada enemigo lo simula un jugador (su dueño) y los demás
/// lo ven como una marioneta que sigue lo que el dueño envía. Si dos jugadores simulan el mismo enemigo, manda el de
/// rango más bajo (un número al azar por partida); si el dueño se aleja o se desconecta, lo hereda quien siga cerca.
/// Los golpes a un enemigo ajeno viajan a su dueño, y cuando muere, muere para todos y todos los cercanos cobran.
/// Viaja como eventos con código por el WebSocket del multijugador (40: estados, 41: daño).
/// </summary>
public class EnemySync : MonoBehaviour
{
    static EnemySync inst;
    public static EnemySync I
    {
        get
        {
            if (inst == null && Game.I != null) inst = Game.I.gameObject.AddComponent<EnemySync>();
            return inst;
        }
    }

    public const int States = 40, Damage = 41;
    const float ShareRange = 80f, Stale = 2.5f;
    const int MaxChars = 380;

    int rank, seq, cursor;
    float sendIn, damageIn, frozen;
    readonly Dictionary<int, int> lastSeq = new Dictionary<int, int>();
    readonly Dictionary<int, float> deadUntil = new Dictionary<int, float>();      // recién muertos: no se resucitan con un mensaje viejo
    readonly Dictionary<int, float> deadNotice = new Dictionary<int, float>();     // muertes propias que aún se anuncian
    readonly Dictionary<int, float> pendingDamage = new Dictionary<int, float>();
    readonly List<int> scratch = new List<int>();
    readonly StringBuilder sb = new StringBuilder(400);

    /// <summary>Mensajes de estado enviados y recibidos (diagnóstico).</summary>
    public int Sent { get; private set; }
    public int Received { get; private set; }
    public int Rank { get { return rank; } }

    void Awake() { rank = Random.Range(2, 999999); }

    static string N(float v) { return Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture); }
    static bool Int(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }

    // ------------------------------------------------------------------ Avisos desde el juego

    /// <summary>Un enemigo que simulas ha muerto: se anuncia varias veces para que muera en todas las pantallas.</summary>
    public void Died(int slot)
    {
        if (slot < 0) return;
        deadNotice[slot] = Time.unscaledTime + 3f;
        deadUntil[slot] = Time.unscaledTime + 5f;
        sendIn = 0f;
    }

    /// <summary>Golpeaste a un enemigo que simula otro jugador: el daño (fracción de su vida) viaja a su dueño.</summary>
    public void Hurt(int slot, float fraction)
    {
        if (slot < 0 || fraction <= 0f) return;
        float have;
        pendingDamage.TryGetValue(slot, out have);
        pendingDamage[slot] = have + fraction;
    }

    // ------------------------------------------------------------------ Envío

    void Update()
    {
        var g = Game.I;
        if (g == null || g.player == null) return;
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        int count = g.SlotCount;

        // Marionetas sin noticias de su dueño: pasan a simularse aquí
        for (int i = 0; i < count; i++)
        {
            var e = g.SlotEnemy(i);
            if (e != null && e.Puppet && now - e.LastNet > Stale) e.Release();
        }
        if (Net.I == null || !Net.I.InCompany) { pendingDamage.Clear(); deadNotice.Clear(); return; }
        // Con un menú abierto tu juego está detenido: dejas de mandar el estado de tus enemigos para que otro
        // jugador los siga moviendo (los heredan a los pocos segundos y los recuperas como marionetas)
        frozen = Time.timeScale < 0.05f ? frozen + dt : 0f;

        // Daño a enemigos ajenos, agrupado
        damageIn -= dt;
        if (pendingDamage.Count > 0 && damageIn <= 0f)
        {
            sb.Length = 0;
            foreach (var kv in pendingDamage)
            {
                if (sb.Length > MaxChars - 12) break;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(kv.Key).Append(',').Append(N(Mathf.Clamp01(kv.Value) * 1000f));
            }
            pendingDamage.Clear();
            Net.I.SendCode(Damage, sb.ToString());
            damageIn = 0.15f;
        }

        // Estado de los enemigos que simulas y que tienen a otro jugador cerca
        sendIn -= dt;
        if (sendIn > 0f || frozen > 0.6f) return;
        sb.Length = 0;
        sb.Append(rank).Append('|').Append(seq).Append('|');
        int head = sb.Length, records = 0;
        bool hot = false;

        scratch.Clear();
        foreach (var kv in deadNotice) if (kv.Value < now) scratch.Add(kv.Key);
        foreach (int k in scratch) deadNotice.Remove(k);
        foreach (var kv in deadNotice)
        {
            if (sb.Length > MaxChars - 24) break;
            if (records++ > 0) sb.Append(';');
            sb.Append(kv.Key).Append(",0,0,0,0,0");
            hot = true;
        }
        for (int n = 0; n < count; n++)
        {
            int i = (cursor + n) % count;
            var e = g.SlotEnemy(i);
            if (e == null || e.Puppet || !e.Alive || !PlayerNear(e.transform.position)) continue;
            if (sb.Length > MaxChars - 24) { cursor = i; break; }
            if (records++ > 0) sb.Append(';');
            Vector3 p = e.transform.position;
            sb.Append(i).Append(',').Append(N(p.x * 10f)).Append(',').Append(N(p.z * 10f)).Append(',')
              .Append(Mathf.Clamp(Mathf.CeilToInt(e.hp / e.maxHp * 100f), 1, 100)).Append(',').Append(e.NetAI).Append(',').Append(e.AttackCount % 10);
            if (e.NetAI != 0) hot = true;
        }
        // En combate, cinco veces por segundo; si solo pasean, una vez por segundo
        sendIn = hot ? 0.2f : 1f;
        if (records == 0) return;
        seq = (seq + 1) % 1000;
        Net.I.SendCode(States, sb.ToString());
        Sent++;
    }

    static bool PlayerNear(Vector3 p)
    {
        foreach (var rp in Net.I.Players)
            if (rp != null && (rp.transform.position - p).sqrMagnitude < ShareRange * ShareRange) return true;
        return false;
    }

    // ------------------------------------------------------------------ Recepción

    public void OnEvent(RemotePlayer from, int code, string msg)
    {
        var g = Game.I;
        if (g == null || g.player == null || string.IsNullOrEmpty(msg) || g.DungeonActive) return;
        if (code == Damage) { ApplyDamage(g, from, msg); return; }
        if (code != States) return;

        string[] parts = msg.Split('|');
        int other, s;
        if (parts.Length < 3 || !Int(parts[0], out other) || !Int(parts[1], out s) || other == rank) return;
        // Los mensajes pueden llegar desordenados: los viejos se descartan
        int last;
        if (lastSeq.TryGetValue(other, out last))
        {
            int diff = (s - last + 1000) % 1000;
            if (diff == 0 || diff > 500) return;
        }
        lastSeq[other] = s;
        Received++;

        float now = Time.unscaledTime;
        Vector3 me = g.player.transform.position;
        int count = g.SlotCount;
        foreach (string rec in parts[2].Split(';'))
        {
            string[] f = rec.Split(',');
            int i, x, z, hp, state, attack;
            if (f.Length < 6 || !Int(f[0], out i) || !Int(f[1], out x) || !Int(f[2], out z) || !Int(f[3], out hp) || !Int(f[4], out state) || !Int(f[5], out attack)) continue;
            if (i < 0 || i >= count) continue;
            var e = g.SlotEnemy(i);
            if (hp <= 0)
            {
                // Murió en la pantalla de su dueño: muere aquí también, y si estabas cerca cuenta como tuyo
                deadUntil[i] = now + 5f;
                if (e != null && (e.Puppet || other < rank || frozen > 0.6f)) e.NetKill((e.transform.position - me).sqrMagnitude < 50f * 50f);
                g.SlotKilled(i);
                continue;
            }
            float until;
            if (deadUntil.TryGetValue(i, out until) && now < until) continue;
            Vector3 pos = World.Ground(x / 10f, z / 10f);
            if (e == null)
            {
                if ((pos - me).sqrMagnitude > 135f * 135f) continue;
                e = g.SlotSpawn(i, pos);
                if (e == null) continue;
                e.NetState(other, pos, hp / 100f, state, attack);
            }
            else if (e.Puppet)
            {
                if (other == e.Owner || other < e.Owner || now - e.LastNet > 1.2f) e.NetState(other, pos, hp / 100f, state, attack);
            }
            // Los dos lo simulaban: manda el de rango más bajo (o el otro, si aquí el juego está en pausa)
            else if (other < rank || frozen > 0.6f) e.NetState(other, pos, hp / 100f, state, attack);
        }
    }

    void ApplyDamage(Game g, RemotePlayer from, string msg)
    {
        int count = g.SlotCount;
        foreach (string rec in msg.Split(';'))
        {
            string[] f = rec.Split(',');
            int i, permille;
            if (f.Length < 2 || !Int(f[0], out i) || !Int(f[1], out permille) || i < 0 || i >= count) continue;
            var e = g.SlotEnemy(i);
            if (e == null || e.Puppet || !e.Alive) continue;
            Vector3 src = from != null ? from.transform.position : e.transform.position;
            e.Hit(e.maxHp * Mathf.Clamp(permille, 0, 1000) / 1000f, src, 1.5f);
        }
    }
}
