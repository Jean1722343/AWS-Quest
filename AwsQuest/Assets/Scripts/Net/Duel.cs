using System.Collections;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Duelos entre jugadores en el Coliseo. Dos jugadores de la misma sala, dentro de la arena, acuerdan una apuesta
/// de créditos: cada uno la pone al empezar y el ganador se lleva las dos (el que pierde le paga al otro).
/// Los dos luchan con la misma vida de duelo (100 puntos) y el daño se mide en golpes, no en nivel: gana la habilidad.
/// Los mensajes viajan como eventos con código por el mismo WebSocket del multijugador (API Gateway + Lambda).
/// </summary>
public class Duel : MonoBehaviour
{
    static Duel inst;
    public static Duel I
    {
        get
        {
            if (inst == null && Game.I != null) inst = Game.I.gameObject.AddComponent<Duel>();
            return inst;
        }
    }

    // Códigos de evento del duelo
    public const int Challenge = 30, Accept = 31, Decline = 32, HitCode = 33, HpCode = 34, Lost = 35, TimeUp = 36;
    public const float MaxHp = 100f, Duration = 120f;
    public static readonly int[] Stakes = { 25, 50, 100 };

    enum Phase { None, Asking, Asked, Countdown, Fight }
    Phase phase;
    RemotePlayer rival;
    DuelTarget target;
    string nonce = "", rivalName = "", lastNonce = "";
    int stake, lastStake;
    bool challenger;
    float timer, myHp, rivalHp, outside, offline, pending, flushIn, lostAt = -100f;

    /// <summary>Hay un duelo en marcha (cuenta atrás o combate).</summary>
    public bool Active { get { return phase == Phase.Countdown || phase == Phase.Fight; } }
    public bool Busy { get { return phase != Phase.None; } }
    public string RivalName { get { return rivalName; } }
    public float MyHp { get { return myHp; } }
    public float RivalHp { get { return rivalHp; } }

    public static bool InArena(Vector3 p, float margin = 0f)
    {
        float dx = p.x - Story.Coliseum.x, dz = p.z - Story.Coliseum.y;
        return dx * dx + dz * dz < (Story.ColiseumRadius + margin) * (Story.ColiseumRadius + margin);
    }

    static string F(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
    /// <summary>Nombre tal como viaja por la red (el servidor lo recorta a 16 letras).</summary>
    static string Key(string n) { n = (n ?? "").Trim(); return n.Length > 16 ? n.Substring(0, 16) : n; }
    static float P(string s) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f; }

    // ------------------------------------------------------------------ Retar y aceptar

    /// <summary>Por qué no puedes retar a ese jugador ahora mismo (o null si puedes).</summary>
    public string WhyNot(RemotePlayer rp, int amount)
    {
        var g = Game.I;
        if (Net.I == null || !Net.I.IsConnected) return "Sin conexión con el multijugador";
        if (Busy) return "Ya tienes un duelo pendiente";
        if (rp == null) return "Ese jugador ya no está";
        if (g.save.credits < amount) return "No tienes " + amount + " créditos";
        if (!InArena(g.player.transform.position, 3f)) return "Tienes que estar dentro del coliseo";
        if (!InArena(rp.transform.position, 3f)) return rp.PlayerName + " tiene que entrar al coliseo";
        return null;
    }

    public void Ask(RemotePlayer rp, int amount)
    {
        string why = WhyNot(rp, amount);
        if (why != null) { Game.I.Toast(why); return; }
        rival = rp;
        rivalName = rp.PlayerName;
        stake = amount;
        challenger = true;
        nonce = Random.Range(1000, 9999).ToString();
        phase = Phase.Asking;
        timer = 25f;
        Net.I.SendCode(Challenge, nonce + "|" + amount + "|" + Key(rp.PlayerName));
        Game.I.Toast("Reto enviado a " + rivalName + " por " + amount + " créditos. Esperando su respuesta...");
    }

    public void OnEvent(RemotePlayer from, int code, string msg)
    {
        var g = Game.I;
        if (from == null || g == null || g.player == null || string.IsNullOrEmpty(msg)) return;
        string[] p = msg.Split(new[] { '|' }, 3);
        if (code == Challenge)
        {
            if (p.Length < 3 || Key(p[2]) != Key(LeaderboardUI.PlayerName)) return;   // el reto es para otro jugador
            int amount;
            if (!int.TryParse(p[1], out amount) || amount <= 0 || amount > 1000) return;
            // Los dos se retaron a la vez: vale el reto de número más bajo y el otro lo da por aceptado
            if (phase == Phase.Asking && from == rival)
            {
                int mine, theirs;
                int.TryParse(nonce, out mine);
                int.TryParse(p[0], out theirs);
                if (mine <= theirs) return;
                if (g.save.credits < amount) { Net.I.SendCode(Decline, p[0] + "|3"); return; }
                stake = amount;
                challenger = false;
                nonce = p[0];
                Net.I.SendCode(Accept, nonce);
                Begin();
                return;
            }
            // Ocupado de verdad (otro duelo, diálogo, examen, cinemática, caído). Un menú normal abierto no cuenta:
            // el aviso del reto lo sustituye (antes, con la lista del coliseo abierta en los dos móviles, ningún reto llegaba).
            bool busy = Busy || g.CinematicActive || !g.player.Alive || g.ui.DialogueActive || (g.ui.ModalOpen ? !g.ui.ModalClosable : g.Paused);
            int no = busy ? 1 : !InArena(g.player.transform.position, 3f) ? 2 : g.save.credits < amount ? 3 : 0;
            if (no != 0) { Net.I.SendCode(Decline, p[0] + "|" + no); return; }
            rival = from;
            rivalName = from.PlayerName;
            stake = amount;
            challenger = false;
            nonce = p[0];
            phase = Phase.Asked;
            timer = 22f;
            AudioFx.Play("quest", 0.8f);
            g.ui.Confirm("¡Te retan a un duelo!", rivalName + " (nivel " + from.Level + ") te reta en el Coliseo.\n\nApuesta: " + amount +
                " créditos. Quien pierda se los paga al ganador.\nLos dos luchan con 100 puntos de vida: el nivel no da ventaja.", "Aceptar", "Rechazar", Agree, Refuse);
        }
        else if (code == Accept)
        {
            if (phase == Phase.Asking && from == rival && p[0] == nonce)
            {
                if (g.save.credits < stake) { Net.I.SendCode(Lost, nonce); Clear(); return; }
                Begin();
            }
        }
        else if (code == Decline)
        {
            if (phase != Phase.Asking || from != rival || p[0] != nonce) return;
            int why = p.Length > 1 ? (int)P(p[1]) : 0;
            g.Toast(rivalName + (why == 1 ? " está ocupado ahora mismo." : why == 2 ? " no está dentro del coliseo." : why == 3 ? " no tiene créditos suficientes." : " ha rechazado el duelo."));
            Clear();
        }
        else if (code == HitCode)
        {
            if (phase == Phase.Fight && from == rival && p.Length > 1 && p[0] == nonce) TakeHit(P(p[1]));
        }
        else if (code == HpCode)
        {
            if (!Active || from != rival || p.Length < 2 || p[0] != nonce) return;
            rivalHp = Mathf.Clamp(P(p[1]), 0f, MaxHp);
            if (rivalHp <= 0f && phase == Phase.Fight) Finish(1, "Dejaste a " + rivalName + " sin vida.");
        }
        else if (code == Lost)
        {
            if (Active && from == rival && p[0] == nonce) Finish(1, rivalName + " ha caído.");
            else if (p[0] == lastNonce && Time.unscaledTime - lostAt < 4f)
            {
                // Los dos cayeron a la vez: nadie paga
                lostAt = -100f;
                g.save.duelLosses = Mathf.Max(0, g.save.duelLosses - 1);
                g.GiveCredits(lastStake);
                g.Toast("¡Doble K.O.! Se devuelve la apuesta.");
                g.SaveNow();
            }
        }
        else if (code == TimeUp)
        {
            // Lo decide quien retó: 0 ganó el retador, 1 ganó el retado, 2 empate
            if (!Active || challenger || from != rival || p.Length < 2 || p[0] != nonce) return;
            int r = (int)P(p[1]);
            Finish(r == 2 ? 2 : r == 1 ? 1 : 0, "Se acabó el tiempo.");
        }
    }

    void Agree()
    {
        var g = Game.I;
        if (phase != Phase.Asked) return;
        if (rival == null || g.save.credits < stake || !InArena(g.player.transform.position, 3f))
        {
            Net.I.SendCode(Decline, nonce + "|" + (rival == null ? 0 : g.save.credits < stake ? 3 : 2));
            g.Toast("No se pudo empezar el duelo.");
            Clear();
            return;
        }
        Net.I.SendCode(Accept, nonce);
        Begin();
    }

    void Refuse()
    {
        if (phase != Phase.Asked) return;
        Net.I.SendCode(Decline, nonce + "|0");
        Clear();
    }

    // ------------------------------------------------------------------ Combate

    void Begin()
    {
        var g = Game.I;
        if (g.ui.ModalOpen) g.ui.CloseModal();
        g.save.credits -= stake;   // la apuesta se pone al empezar: el ganador se lleva las dos
        myHp = rivalHp = MaxHp;
        pending = 0f;
        outside = offline = 0f;
        phase = Phase.Countdown;
        timer = 3.6f;
        // Cada uno a un lado de la arena, mirándose
        float side = challenger ? -1f : 1f;
        g.player.Teleport(World.Ground(Story.Coliseum.x + side * Story.ColiseumRadius * 0.55f, Story.Coliseum.y));
        g.player.transform.rotation = Quaternion.Euler(0, challenger ? 90f : -90f, 0);
        g.cam.SnapBehind();
        Net.I.SendState(true);
        AudioFx.Play("quest", 1f);
        g.ui.BigText("¡Duelo!", "Contra " + rivalName + "  ·  apuesta de " + stake + " créditos");
        g.SaveNow();
    }

    void Fight()
    {
        phase = Phase.Fight;
        timer = Duration;
        if (rival != null)
        {
            target = rival.gameObject.AddComponent<DuelTarget>();
            target.displayName = rivalName;
        }
        AudioFx.Play("levelup", 0.6f);
    }

    /// <summary>Uno de tus ataques alcanzó al rival. El daño se mide en golpes: uno normal quita 8 puntos.</summary>
    public void Dealt(float amount)
    {
        if (phase != Phase.Fight) return;
        float basic = 12f + Game.I.save.level * 3f;
        float points = Mathf.Clamp(amount / basic * 8f, 1f, 25f);
        pending += points;
        rivalHp = Mathf.Max(1f, rivalHp - points);   // estimación; la vida real la dice el rival
    }

    void TakeHit(float points)
    {
        var g = Game.I;
        points = Mathf.Clamp(points, 0f, 60f);
        Vector3 from = rival != null ? rival.transform.position : g.player.transform.position;
        if (!g.player.DuelHit(from))
        {
            VFX.Number(g.player.transform.position + Vector3.up * 2.6f, "¡Esquivado!", new Color(0.6f, 0.9f, 1f), 0.11f);
        }
        else
        {
            myHp = Mathf.Max(0f, myHp - points);
            VFX.Number(g.player.transform.position + Vector3.up * 2.6f, "-" + Mathf.RoundToInt(points), new Color(1f, 0.35f, 0.3f), 0.12f);
        }
        Net.I.SendCode(HpCode, nonce + "|" + F(myHp));
        if (myHp <= 0f) GiveUp("Te quedaste sin vida.");
    }

    /// <summary>Pierdes el duelo (sin vida, saliste de la arena, caíste ante un enemigo...).</summary>
    void GiveUp(string why)
    {
        if (!Active) return;
        string n = nonce;
        Net.I.SendCode(Lost, n);
        StartCoroutine(Repeat(n));
        Finish(0, why);
    }

    IEnumerator Repeat(string n)
    {
        yield return new WaitForSecondsRealtime(1f);
        if (Net.I != null) Net.I.SendCode(Lost, n);
    }

    /// <summary>result: 0 perdiste, 1 ganaste, 2 empate.</summary>
    void Finish(int result, string why)
    {
        if (!Active) return;
        var g = Game.I;
        string name = rivalName;
        int bet = stake;
        lastNonce = nonce;
        lastStake = bet;
        Clear();
        if (result == 1)
        {
            g.GiveCredits(bet * 2);
            g.save.duelWins++;
            AudioFx.Play("levelup", 1f);
            VFX.Pillar(g.player.transform.position, new Color(1f, 0.85f, 0.3f), 10f);
            g.ui.BigText("¡Victoria!", why + "\n" + name + " te paga " + bet + " créditos");
        }
        else if (result == 2)
        {
            g.GiveCredits(bet);
            g.ui.BigText("Empate", why + "\nSe devuelve la apuesta");
        }
        else
        {
            g.save.duelLosses++;
            lostAt = Time.unscaledTime;
            AudioFx.Play("hurt", 1f);
            g.ui.BigText("Derrota", why + "\nLe pagas " + bet + " créditos a " + name);
        }
        g.SaveNow();
    }

    void Clear()
    {
        phase = Phase.None;
        if (target != null) Destroy(target);
        target = null;
        rival = null;
        pending = 0f;
        if (Game.I != null && Game.I.ui != null) Game.I.ui.DuelHud(false, "", "", 0f, 0f, "");
    }

    void Update()
    {
        var g = Game.I;
        if (g == null || g.player == null || phase == Phase.None) return;
        float dt = Time.unscaledDeltaTime;
        timer -= dt;

        if (phase == Phase.Asking || phase == Phase.Asked)
        {
            if (timer <= 0f || rival == null)
            {
                if (phase == Phase.Asked && g.ui.ModalOpen) g.ui.CloseModal();
                g.Toast(phase == Phase.Asking ? rivalName + " no respondió al reto." : "El reto de " + rivalName + " caducó.");
                Clear();
            }
            else if (phase == Phase.Asking)
                g.ui.DuelHud(true, LeaderboardUI.PlayerName, rivalName, 1f, 1f, "Esperando\n" + Mathf.CeilToInt(timer) + " s");
            return;
        }

        // Abandonos: el rival se fue, perdiste la conexión, saliste de la arena o caíste ante un enemigo
        if (rival == null) { Finish(1, rivalName + " abandonó el duelo."); return; }
        offline = Net.I != null && Net.I.IsConnected ? 0f : offline + dt;
        if (offline > 8f) { Finish(0, "Perdiste la conexión."); return; }
        if (!g.player.Alive) { GiveUp("Caíste durante el duelo."); return; }
        outside = InArena(g.player.transform.position, 5f) ? 0f : outside + dt;
        if (outside > 3f) { GiveUp("Saliste de la arena."); return; }

        string center;
        if (phase == Phase.Countdown)
        {
            center = timer > 0.6f ? Mathf.CeilToInt(timer - 0.6f).ToString() : "¡Ya!";
            if (timer <= 0f) Fight();
        }
        else
        {
            // Los golpes se envían agrupados (como mucho 6 veces por segundo)
            flushIn -= dt;
            if (pending > 0f && flushIn <= 0f)
            {
                Net.I.SendCode(HitCode, nonce + "|" + F(pending));
                pending = 0f;
                flushIn = 0.16f;
            }
            center = outside > 0.2f ? "¡Vuelve! " + Mathf.CeilToInt(3f - outside) : Mathf.CeilToInt(Mathf.Max(0f, timer)) + " s";
            if (timer <= 0f)
            {
                if (challenger)
                {
                    int r = Mathf.Abs(myHp - rivalHp) < 0.5f ? 2 : myHp > rivalHp ? 0 : 1;
                    Net.I.SendCode(TimeUp, nonce + "|" + r);
                    Finish(r == 2 ? 2 : r == 0 ? 1 : 0, "Se acabó el tiempo.");
                    return;
                }
                // El retado espera el veredicto; si no llega, decide con lo que sabe
                if (timer < -6f) { Finish(Mathf.Abs(myHp - rivalHp) < 0.5f ? 2 : myHp > rivalHp ? 1 : 0, "Se acabó el tiempo."); return; }
            }
        }
        g.ui.DuelHud(true, LeaderboardUI.PlayerName, rivalName, myHp / MaxHp, rivalHp / MaxHp, center + "\n" + stake + " ¢");
    }
}

/// <summary>El rival durante un duelo: todos tus ataques (golpes, patadas, hechizos, proyectiles) pueden alcanzarlo.</summary>
public class DuelTarget : Unit
{
    void Awake()
    {
        radius = 0.9f;
        maxHp = hp = Duel.MaxHp;
        level = 1;
    }

    protected override void OnHit(float amount)
    {
        hp = maxHp;   // su vida de verdad la lleva su propio juego
        if (Duel.I != null) Duel.I.Dealt(amount);
    }

    protected override void Die() { hp = maxHp; }
}

/// <summary>Altar del Coliseo: abre la lista de jugadores a los que puedes retar.</summary>
public class ColiseumPoint : Interactable
{
    public override string Label { get { return "Coliseo: retar a un duelo"; } }
    public override bool Available { get { return Duel.I == null || !Duel.I.Active; } }
    public override void Use() { Game.I.ui.OpenColiseum(); }
}
