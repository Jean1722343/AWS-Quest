using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Net.WebSockets;
using System.Threading;
#else
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Multijugador en tiempo real: ves a otros jugadores (otros Codys) moverse, bailar y lograr hazañas.
/// Usa un API WebSocket de Amazon API Gateway + Lambda + DynamoDB (ver backend/).
/// </summary>
public class Net : MonoBehaviour
{
    public static Net I { get; private set; }

    [Serializable]
    public class RoomInfo { public string room; public int players; }

    [Serializable]
    class Msg
    {
        public string action, t, id, n, msg, room, d;
        public float x, z, r, ts;
        public int a, e, l, c, k, w, m, s, goal, total, players;
        public RoomInfo[] list;
    }

    // ------------------------------------------------------------------ Salas
    public static readonly string[] Rooms = { "nubaria-1", "nubaria-2", "nubaria-3", "nubaria-4" };
    public string Room { get; private set; }
    public int RoomPlayers { get; private set; }
    public RoomInfo[] RoomList = new RoomInfo[0];
    public bool IsConnected { get { return connected; } }
    /// <summary>Hay más jugadores en tu sala: el mundo (por ejemplo, la hora del día) se comparte con ellos.</summary>
    public bool InCompany { get { return connected && (RoomPlayers > 1 || others.Count > 0); } }
    /// <summary>Alguien de tu sala está hablando ahora mismo (para no devolverle su propia voz por el micrófono).</summary>
    public bool SomeoneSpeaking { get { foreach (var kv in others) if (kv.Value != null && kv.Value.Speaking) return true; return false; } }

    /// <summary>Entra en otra sala: dejas de ver a los de la anterior y la dificultad se ajusta a la nueva.</summary>
    public void JoinRoom(string room)
    {
        if (Array.IndexOf(Rooms, room) < 0) room = Rooms[0];
        Room = room;
        PlayerPrefs.SetString("room", room);
        foreach (var id in new List<string>(others.Keys)) Remove(id);
        if (connected) { Send("{\"action\":\"join\",\"room\":\"" + room + "\"}"); SendState(true); }
    }

    public void RequestRooms() { if (connected) Send("{\"action\":\"rooms\"}"); }

    /// <summary>Jugadores de tu sala que ves ahora mismo.</summary>
    public IEnumerable<RemotePlayer> Players { get { return others.Values; } }

    public string Status = "desconectado";
    public int Online { get { return others.Count + (connected ? 1 : 0); } }

    readonly Dictionary<string, RemotePlayer> others = new Dictionary<string, RemotePlayer>();
    readonly Queue<string> inbox = new Queue<string>();
    readonly Queue<string> outbox = new Queue<string>();
    string pendingMove;   // solo interesa la última posición: si la red va lenta no se acumulan las antiguas
    bool connected, connecting, sending, settle;
    float reconnectTimer, lastSend;
    Vector3 lastPos;
    float lastRot;
    int lastAnim = -1, lastEmote = -2, lastGear = -1;
    string url;

    static readonly Color[] Palette =
    {
        new Color(1f, 0.6f, 0f), new Color(0.3f, 0.6f, 1f), new Color(0.95f, 0.3f, 0.45f), new Color(0.6f, 0.35f, 0.9f),
        new Color(0.2f, 0.8f, 0.7f), new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.95f, 0.95f), new Color(0.3f, 0.3f, 0.35f)
    };

    public static int ColorIndex { get { return Mathf.Abs(LeaderboardUI.PlayerId.GetHashCode()) % Palette.Length; } }

    void Awake()
    {
        I = this;
        Room = PlayerPrefs.GetString("room", Rooms[0]);
        RoomPlayers = 1;
        url = AwsConfig.Get.ws;
        Status = string.IsNullOrEmpty(url) ? "sin configurar (despliega el backend)" : "conectando...";
    }

    void Update()
    {
        if (string.IsNullOrEmpty(url)) return;
        if (!connected && !connecting)
        {
            reconnectTimer -= Time.unscaledDeltaTime;
            if (reconnectTimer <= 0f) Connect();
        }
        Poll();
        while (inbox.Count > 0) Handle(inbox.Dequeue());

        // Quitar jugadores que llevan tiempo sin enviar nada
        var stale = new List<string>();
        foreach (var kv in others) if (Time.unscaledTime - kv.Value.lastSeen > 15f) stale.Add(kv.Key);
        foreach (var id in stale) Remove(id);
    }

    void Handle(string json)
    {
        Msg m;
        try { m = JsonUtility.FromJson<Msg>(json); }
        catch (ArgumentException) { return; }
        if (m == null || string.IsNullOrEmpty(m.t)) return;
        if (m.t == "move")
        {
            RemotePlayer rp;
            if (!others.TryGetValue(m.id, out rp))
            {
                rp = RemotePlayer.Create(m.n, Palette[Mathf.Abs(m.c) % Palette.Length]);
                rp.Tint = Palette[Mathf.Abs(m.c) % Palette.Length];
                rp.Snap(new Vector3(m.x, 0, m.z));
                others[m.id] = rp;
                if (Game.I != null) Game.I.Toast((string.IsNullOrEmpty(m.n) ? "Un arquitecto" : m.n) + " ha entrado en Nubaria");
            }
            rp.Receive(m.n, m.l, new Vector3(m.x, 0, m.z), m.r, m.a, m.e, m.w, m.m, m.ts);
            rp.SetSkin(m.s);
        }
        else if (m.t == "voice")
        {
            RemotePlayer speaker;
            if (!string.IsNullOrEmpty(m.id) && others.TryGetValue(m.id, out speaker) && speaker != null) speaker.Voice(m.d);
        }
        else if (m.t == "leave") Remove(m.id);
        else if (m.t == "world" && Game.I != null) Game.I.OnWorldProgress(m.k, m.goal);
        else if (m.t == "worldwin" && Game.I != null) Game.I.OnWorldWin(m.goal);
        else if (m.t == "event" && Game.I != null && m.k > 0)
        {
            RemotePlayer from = null;
            if (!string.IsNullOrEmpty(m.id)) others.TryGetValue(m.id, out from);
            Game.I.OnNetEvent(from, m.k, m.msg);
        }
        else if (m.t == "event" && Game.I != null && !string.IsNullOrEmpty(m.msg)) Game.I.Toast(m.msg);
        else if (m.t == "rooms" && m.list != null)
        {
            RoomList = m.list;
            foreach (var ri in m.list) if (ri.room == Room) RoomPlayers = Mathf.Max(1, ri.players);
        }
        else if (m.t == "roomcount" && m.room == Room)
        {
            int before = RoomPlayers;
            RoomPlayers = Mathf.Max(1, m.players);
            // Alguien acaba de entrar: que te vea enseguida donde estás
            if (RoomPlayers > before) SendState(true);
            if (RoomPlayers != before && Game.I != null)
                Game.I.Toast("Sala " + Room + ": " + RoomPlayers + (RoomPlayers == 1 ? " jugador" : " jugadores") +
                             (RoomPlayers > 1 ? "  ·  dificultad +" + Mathf.RoundToInt((Game.PartyScale - 1f) * 100f) + " %" : ""));
        }
    }

    void Remove(string id)
    {
        RemotePlayer rp;
        if (others.TryGetValue(id, out rp))
        {
            if (rp != null) Destroy(rp.gameObject);
            others.Remove(id);
        }
    }

    /// <summary>Envía la posición (solo si cambió o cada pocos segundos).</summary>
    public void SendState(bool force = false)
    {
        if (!connected || Player.I == null) return;
        var p = Player.I;
        int anim = p.rig.AnimCode, emote = p.rig.CurrentEmote;
        bool moved = Vector3.Distance(p.transform.position, lastPos) > 0.04f || Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y, lastRot)) > 4f;
        // Arma y armaduras, para que los demás te vean tal como vas equipado
        var sv = Game.I.save;
        int weapon = 0, armor = 0;
        for (int i = 0; i < Weapons.All.Length; i++) if (Weapons.All[i].id == sv.weapon) weapon = i;
        for (int i = 0; i < Story.Armors.Length; i++) if (sv.armors.Contains(Story.Armors[i].id)) armor |= 1 << i;
        int gear = weapon * 1000 + armor + Cody.Selected * 100000;
        // Cada mensaje cuesta (API Gateway cobra por mensaje y lo reenvía a toda la sala):
        // a solas basta un latido cada 3 s; acompañado, 10 envíos por segundo a ritmo fijo, cada uno con su
        // marca de tiempo: quien lo recibe los ordena y reproduce el movimiento sin saltos (interpolación).
        if (!force)
        {
            float since = Time.unscaledTime - lastSend;
            bool changed = moved || anim != lastAnim || emote != lastEmote || gear != lastGear;
            bool alone = RoomPlayers <= 1 && others.Count == 0;
            if (alone) { if (since < 3f) return; }
            else if (changed) { if (since < 0.1f) return; settle = true; }
            else if (settle) { if (since < 0.1f) return; settle = false; }   // un envío más al detenerse: así nadie te ve pasarte de largo
            else if (since < 3f) return;
        }
        lastGear = gear;
        lastPos = p.transform.position;
        lastRot = p.transform.eulerAngles.y;
        lastAnim = anim;
        lastEmote = emote;
        lastSend = Time.unscaledTime;
        var m = new Msg
        {
            action = "move", n = LeaderboardUI.PlayerName, x = Mathf.Round(p.transform.position.x * 100f) / 100f, z = Mathf.Round(p.transform.position.z * 100f) / 100f,
            r = Mathf.Round(p.transform.eulerAngles.y), ts = Mathf.Round(Mathf.Repeat(Time.unscaledTime, 1000f) * 1000f) / 1000f + 0.001f, a = anim, e = emote, l = Game.I.save.level, c = ColorIndex, w = weapon, m = armor, s = Cody.Selected, room = Room
        };
        pendingMove = JsonUtility.ToJson(m);
        Flush();
    }

    public void SendKill()
    {
        if (connected) Send("{\"action\":\"kill\"}");
    }

    /// <summary>Jugador remoto más cercano dentro del radio (para el bono de equipo).</summary>
    public string NearbyTeammate(Vector3 p, float radius)
    {
        foreach (var kv in others)
            if (kv.Value != null && Vector3.Distance(kv.Value.transform.position, p) < radius) return kv.Value.PlayerName;
        return null;
    }

    public void SendEvent(string text)
    {
        if (!connected) return;
        Send(JsonUtility.ToJson(new Msg { action = "event", msg = text, room = Room }));
    }

    /// <summary>Un trozo de voz comprimida (base64) para los jugadores de tu sala.</summary>
    public void SendVoice(string data)
    {
        if (connected) Send("{\"action\":\"voice\",\"room\":\"" + Room + "\",\"d\":\"" + data + "\"}");
    }

    /// <summary>Evento con código para los de tu sala: chat rápido (1-6), botín compartido (10), curación compartida (11).</summary>
    public void SendCode(int code, string text = "")
    {
        if (!connected) return;
        Send(JsonUtility.ToJson(new Msg { action = "event", k = code, msg = text, room = Room }));
    }

    void Send(string json)
    {
        if (outbox.Count > 20) outbox.Dequeue();
        outbox.Enqueue(json);
        Flush();
    }

    void Connected()
    {
        connected = true;
        connecting = false;
        Status = "conectado a AWS (API Gateway WebSocket)";
        Send("{\"action\":\"join\",\"room\":\"" + Room + "\"}");
        SendState(true);
        Send("{\"action\":\"world\"}");
    }

    void Disconnected()
    {
        connected = false;
        connecting = false;
        reconnectTimer = 8f;
        Status = "sin conexión, reintentando...";
    }

    string FullUrl { get { return url + "?name=" + Uri.EscapeDataString(LeaderboardUI.PlayerName); } }

#if !UNITY_WEBGL || UNITY_EDITOR
    ClientWebSocket ws;

    async void Connect()
    {
        connecting = true;
        try
        {
            ws = new ClientWebSocket();
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                await ws.ConnectAsync(new Uri(FullUrl), cts.Token);
            Connected();
            ReceiveLoop(ws);
        }
        catch (Exception)
        {
            Disconnected();
        }
    }

    async void ReceiveLoop(ClientWebSocket socket)
    {
        var buffer = new byte[16384];
        var sb = new StringBuilder();
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var res = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (res.MessageType == WebSocketMessageType.Close) break;
                sb.Append(Encoding.UTF8.GetString(buffer, 0, res.Count));
                if (res.EndOfMessage)
                {
                    inbox.Enqueue(sb.ToString());
                    sb.Length = 0;
                }
            }
        }
        catch (Exception) { }
        if (socket == ws) Disconnected();
    }

    async void Flush()
    {
        if (sending || ws == null || ws.State != WebSocketState.Open) return;
        sending = true;
        try
        {
            while ((outbox.Count > 0 || pendingMove != null) && ws.State == WebSocketState.Open)
            {
                string next;
                if (pendingMove != null) { next = pendingMove; pendingMove = null; }
                else next = outbox.Dequeue();
                var bytes = Encoding.UTF8.GetBytes(next);
                await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        catch (Exception) { Disconnected(); }
        sending = false;
    }

    void Poll() { }

    void OnDestroy()
    {
        if (I == this) I = null;
        try { if (ws != null) ws.Abort(); } catch (Exception) { }
    }
#else
    [DllImport("__Internal")] static extern void WsConnect(string url);
    [DllImport("__Internal")] static extern int WsState();
    [DllImport("__Internal")] static extern void WsSend(string data);
    [DllImport("__Internal")] static extern string WsRecv();

    void Connect()
    {
        connecting = true;
        WsConnect(FullUrl);
    }

    void Poll()
    {
        int st = WsState();
        if (connecting && st == 1) Connected();
        else if ((connecting || connected) && st == 3) Disconnected();
        string m;
        while ((m = WsRecv()) != null) inbox.Enqueue(m);
    }

    void Flush()
    {
        if (!connected) return;
        if (pendingMove != null) { WsSend(pendingMove); pendingMove = null; }
        while (outbox.Count > 0) WsSend(outbox.Dequeue());
    }

    void OnDestroy() { if (I == this) I = null; }
#endif
}

/// <summary>Otro jugador conectado: un Cody con pañuelo de color y su nombre encima.</summary>
public class RemotePlayer : MonoBehaviour
{
    public float lastSeen;
    public string PlayerName = "Arquitecto";
    public Color Tint = Color.white;
    public int Level = 1;
    int weapon = -1, armor = -1;
    Cody rig;
    public void SetSkin(int skin) { if (rig != null) rig.SetSkin(skin); }
    TextMesh tag;
    GameObject micIcon;
    int anim, emote = -1;

    // Interpolación de instantáneas: se guarda lo que llega con su marca de tiempo y se dibuja con un pequeño
    // retraso, entre dos posiciones conocidas. Así el movimiento es continuo aunque la red entregue a trompicones.
    struct Snapshot { public double t; public Vector3 p; public float r; }
    readonly List<Snapshot> buffer = new List<Snapshot>(24);
    double newest = double.MinValue, offset, wraps;
    bool hasOffset;
    float lateness, delay = 0.22f, moveAnim, lastAction;
    Vector3 lastDrawn;
    /// <summary>Retraso con el que se dibuja a este jugador (segundos), para diagnóstico.</summary>
    public float Delay { get { return delay; } }

    public static RemotePlayer Create(string name, Color color)
    {
        var go = new GameObject("Jugador " + name);
        var rp = go.AddComponent<RemotePlayer>();
        rp.rig = Cody.Build(go.transform, color, true, 0);
        rp.tag = Geo.Label(go.transform, name, new Vector3(0, 3.4f, 0), 0.08f, color);
        rp.tag.fontStyle = FontStyle.Bold;
        rp.lastSeen = Time.unscaledTime;
        // Micrófono que aparece sobre su cabeza mientras habla
        var mic = new GameObject("Micro");
        mic.transform.SetParent(go.transform, false);
        mic.transform.localPosition = new Vector3(0, 4.15f, 0);
        mic.AddComponent<Billboard>();
        Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), mic.transform, "Fondo", new Vector3(0, 0, 0.02f), Vector3.one * 0.95f,
                 Mat.DecalInstance(new Color(0.9f, 0.2f, 0.2f, 0.95f), Icons.Get("orb").texture));
        Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), mic.transform, "Icono", Vector3.zero, Vector3.one * 0.62f,
                 Mat.DecalInstance(Color.white, Icons.Get("mic").texture));
        mic.SetActive(false);
        rp.micIcon = mic;
        return rp;
    }

    public void Snap(Vector3 p)
    {
        transform.position = lastDrawn = World.Ground(p.x, p.z);
    }

    /// <summary>Guarda la posición recibida en su sitio de la línea de tiempo. Devuelve si es la más reciente.</summary>
    bool Store(Vector3 pos, float rot, float ts)
    {
        double now = Time.unscaledTimeAsDouble, t;
        if (ts <= 0f) t = now;   // servidor o juego antiguo sin marca de tiempo: vale la hora de llegada
        else
        {
            t = ts + wraps * 1000.0;
            if (hasOffset && t < newest - 500.0) { wraps++; t += 1000.0; }        // el reloj del remitente dio la vuelta
            else if (hasOffset && t > newest + 500.0) t -= 1000.0;                // paquete atrasado de antes de la vuelta
        }
        double d = t - now;   // reloj del remitente menos el nuestro (incluye lo que tardó en llegar)
        if (!hasOffset || System.Math.Abs(d - offset) > 3.0)
        {
            // Primera vez, o el otro jugador reinició su juego: se empieza de cero
            buffer.Clear();
            if (hasOffset && ts > 0f) { wraps = 0; t = ts; d = t - now; }
            offset = d;
            hasOffset = true;
            lateness = 0f;
            newest = double.MinValue;
        }
        // El paquete más rápido marca la referencia; cuánto se retrasan los demás decide el colchón
        if (d > offset) offset += (d - offset) * 0.3;
        else offset += (d - offset) * 0.01;
        float late = Mathf.Max(0f, (float)(offset - d));
        lateness = Mathf.Max(late, lateness * 0.97f);

        var snap = new Snapshot { t = t, p = World.Ground(pos.x, pos.z), r = rot };
        int i = buffer.Count;
        while (i > 0 && buffer[i - 1].t > t) i--;
        if (i > 0 && System.Math.Abs(buffer[i - 1].t - t) < 0.0005) return false;   // repetido
        buffer.Insert(i, snap);
        if (buffer.Count > 24) buffer.RemoveAt(0);
        bool latest = t >= newest;
        if (latest) newest = t;
        return latest;
    }

    public void Receive(string name, int level, Vector3 pos, float rot, int a, int e, int w, int m, float ts = 0f)
    {
        lastSeen = Time.unscaledTime;
        // Lo que llega desordenado sirve para el movimiento, pero el estado (arma, baile, ataque) es el del más reciente
        if (!Store(pos, rot, ts)) return;
        Level = level;
        if (w != weapon)
        {
            weapon = w;
            rig.SetWeapon(Weapons.All[Mathf.Clamp(w, 0, Weapons.All.Length - 1)].id);
        }
        if (m != armor)
        {
            armor = m;
            var ids = new List<string>();
            for (int i = 0; i < Story.Armors.Length; i++) if ((m & (1 << i)) != 0) ids.Add(Story.Armors[i].id);
            rig.SetArmor(ids);
        }
        if (!string.IsNullOrEmpty(name)) PlayerName = name;
        int before = anim;
        anim = a;
        if (tag != null) tag.text = (string.IsNullOrEmpty(name) ? "Arquitecto" : name) + "  Nv " + level;
        if (e != emote)
        {
            emote = e;
            if (e >= 0)
            {
                rig.PlayEmote(e);
                if (e < Game.EmoteLines.Length) SpeechBubble.Show(transform, Game.EmoteLines[e][0]);
            }
            else rig.StopEmote();
        }
        // Las acciones se reproducen una vez al empezar (y de nuevo si siguen: un combo), no con cada mensaje
        bool again = a != before || Time.unscaledTime - lastAction > 0.5f;
        if (again && (a == (int)Cody.State.Attack || a == (int)Cody.State.Cast || a == (int)Cody.State.Dodge))
        {
            lastAction = Time.unscaledTime;
            if (a == (int)Cody.State.Attack) rig.PlayAttack(UnityEngine.Random.Range(0, 3));
            else if (a == (int)Cody.State.Cast) rig.PlayCast();
            else rig.PlayDodge();
        }
    }

    // ------------------------------------------------------------------ Voz por proximidad
    AudioSource[] voices;
    AudioClip[] voiceClips;
    int voiceIndex;
    double nextVoice;
    float lastVoice = -10f;
    /// <summary>Colchón de la voz contra los retrasos de la red (segundos): crece si los trozos llegan tarde.</summary>
    double voiceCushion = 0.3;
    float lastLate = -100f;
    readonly float[] carry = new float[3];
    double resPhase;
    /// <summary>Veces que la voz se quedó sin datos (un corte audible), para diagnóstico.</summary>
    public int VoiceGaps { get; private set; }

    /// <summary>
    /// Pasa un trozo a la frecuencia de la salida de audio con interpolación cúbica, usando las últimas muestras del
    /// trozo anterior: así la unión entre trozos es continua. Antes cada trozo se remuestreaba por separado y cada
    /// cuarto de segundo se oía un pequeño chasquido.
    /// </summary>
    float[] Resample(float[] src, int srcRate, int dstRate)
    {
        int n = src.Length;
        double step = (double)srcRate / dstRate;
        var dst = new float[(int)((n - resPhase) / step) + 2];
        int count = 0;
        double p = resPhase;
        while (p < n && count < dst.Length)
        {
            double q = p - 2.0;
            int i = (int)System.Math.Floor(q);
            float f = (float)(q - i);
            float x0 = i - 1 >= 0 ? src[i - 1] : carry[i + 2], x1 = i >= 0 ? src[i] : carry[i + 3],
                  x2 = i + 1 >= 0 ? src[i + 1] : carry[i + 4], x3 = i + 2 >= 0 ? src[i + 2] : carry[i + 5];
            dst[count++] = x1 + 0.5f * f * (x2 - x0 + f * (2f * x0 - 5f * x1 + 4f * x2 - x3 + f * (3f * (x1 - x2) + x3 - x0)));
            p += step;
        }
        resPhase = p - n;
        for (int k = 0; k < 3; k++) carry[k] = src[n - 3 + k];
        if (count != dst.Length) System.Array.Resize(ref dst, count);
        return dst;
    }

    public bool Speaking { get { return Time.unscaledTime - lastVoice < 0.7f; } }
    /// <summary>Trozos de voz programados desde que empezó la partida (diagnóstico).</summary>
    public int VoiceChunks { get; private set; }

    /// <summary>
    /// Reproduce un trozo de voz desde este Cody, en 3D: el volumen cae con la distancia. Cada trozo se programa en el
    /// reloj de audio justo detrás del anterior, con un colchón inicial: suena seguido aunque la red entregue a trompicones.
    /// </summary>
    public void Voice(string data)
    {
        if (string.IsNullOrEmpty(data) || !AudioFx.SoundOn) return;
        byte[] bytes;
        try { bytes = System.Convert.FromBase64String(data); }
        catch (System.FormatException) { return; }
        if (bytes.Length < 200 || bytes.Length > 9000) return;
        int srcRate = bytes.Length >= 3000 ? VoiceChat.Rate : 8000;   // los juegos antiguos envían a 8 kHz
        int rate = AudioSettings.outputSampleRate > 8000 ? AudioSettings.outputSampleRate : 48000;
        var samples = VoiceChat.Decode(bytes);
        if (voices == null)
        {
            voices = new AudioSource[10];
            voiceClips = new AudioClip[10];
            for (int k = 0; k < voices.Length; k++)
            {
                var v = gameObject.AddComponent<AudioSource>();
                v.spatialBlend = 1f;
                v.rolloffMode = AudioRolloffMode.Linear;
                v.minDistance = 8f;
                v.maxDistance = VoiceChat.Range;
                v.dopplerLevel = 0f;
                v.playOnAwake = false;
                v.priority = 0;
                voices[k] = v;
            }
        }
        double now = AudioSettings.dspTime;
        // Empieza a hablar (o hubo un corte), o se acumuló demasiado retraso: se vuelve a colocar con su colchón
        bool restart = nextVoice < now + 0.03 || nextVoice > now + voiceCushion + 1.0;
        if (restart)
        {
            // Si seguía hablando y aun así se acabaron los datos, la red va con retraso: más colchón la próxima vez
            if (Time.unscaledTime - lastVoice < 0.8f) { voiceCushion = System.Math.Min(0.8, voiceCushion + 0.12); lastLate = Time.unscaledTime; VoiceGaps++; }
            nextVoice = now + voiceCushion;
            carry[0] = carry[1] = carry[2] = 0f;
            resPhase = 0.0;
            // Entrada suave: sin chasquido al empezar a mitad de una onda
            int fade = Mathf.Min(samples.Length, srcRate / 100);
            for (int k = 0; k < fade; k++) samples[k] *= (float)k / fade;
        }
        else if (Time.unscaledTime - lastLate > 25f && voiceCushion > 0.3) { voiceCushion = System.Math.Max(0.3, voiceCushion - 0.1); lastLate = Time.unscaledTime; }
        samples = Resample(samples, srcRate, rate);
        if (samples.Length == 0) return;
        int i = voiceIndex;
        voiceIndex = (voiceIndex + 1) % voices.Length;
        var clip = voiceClips[i];
        if (clip == null || clip.samples != samples.Length || clip.frequency != rate)
        {
            if (clip != null) Destroy(clip);
            clip = voiceClips[i] = AudioClip.Create("voz", samples.Length, 1, rate, false);
            voices[i].clip = clip;
        }
        voices[i].Stop();
        clip.SetData(samples, 0);
        voices[i].PlayScheduled(nextVoice);
        nextVoice += (double)samples.Length / rate;
        lastVoice = Time.unscaledTime;
        VoiceChunks++;
    }

    void Update()
    {
        bool speaking = Speaking;
        if (tag != null) tag.color = speaking ? new Color(1f, 0.95f, 0.3f) : Tint;
        if (micIcon != null)
        {
            if (micIcon.activeSelf != speaking) micIcon.SetActive(speaking);
            if (speaking) micIcon.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 9f));
        }
        Interpolate();
    }

    void Interpolate()
    {
        if (buffer.Count == 0) return;
        float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
        // Colchón: un envío (0,1 s) más lo que se retrasa la red, cambiando poco a poco para que no se note
        float wantDelay = Mathf.Clamp(0.13f + lateness * 1.25f, 0.15f, 0.9f);
        // El colchón crece rápido cuando la red empeora (para no quedarse sin datos) y se encoge despacio
        delay = Mathf.MoveTowards(delay, wantDelay, dt * (wantDelay > delay ? 0.8f : 0.08f));
        double rt = Time.unscaledTimeAsDouble + offset - delay;   // instante que se dibuja, en el reloj del remitente
        while (buffer.Count > 2 && buffer[1].t <= rt) buffer.RemoveAt(0);

        Vector3 pos;
        float rot;
        int last = buffer.Count - 1;
        if (last == 0 || rt <= buffer[0].t) { pos = buffer[0].p; rot = buffer[0].r; }
        else if (rt >= buffer[last].t)
        {
            // Aún no llegó lo siguiente: sigue un instante con la última velocidad (como mucho 0,25 s) y se detiene
            var a = buffer[last - 1];
            var b = buffer[last];
            float span = (float)(b.t - a.t);
            Vector3 v = span > 0.02f && span < 0.4f ? (b.p - a.p) / span : Vector3.zero;
            if (v.sqrMagnitude > 400f) v = Vector3.zero;
            pos = b.p + v * Mathf.Min((float)(rt - b.t), 0.25f);
            rot = b.r;
        }
        else
        {
            int i = 0;
            while (i < last - 1 && buffer[i + 1].t <= rt) i++;
            var a = buffer[i];
            var b = buffer[i + 1];
            float k = Mathf.Clamp01((float)((rt - a.t) / System.Math.Max(0.0001, b.t - a.t)));
            // Un salto grande es un viaje rápido o una reaparición: no se desliza por el mapa
            if ((b.p - a.p).sqrMagnitude > 144f) k = k < 1f ? 0f : 1f;
            pos = Vector3.Lerp(a.p, b.p, k);
            rot = Mathf.LerpAngle(a.r, b.r, k);
        }
        // Lo que se dibuja persigue a esa posición con un tope de velocidad: cuando llega un grupo de mensajes
        // atrasados, el otro Cody corre hasta su sitio en vez de aparecer de golpe unos metros más allá.
        // Solo salta de verdad si la distancia es de viaje rápido o reaparición.
        Vector3 gap = pos - lastDrawn;
        float gapLen = gap.magnitude;
        if (gapLen > 0.01f && gapLen < 14f) pos = lastDrawn + gap * Mathf.Min(1f, Mathf.Max(15f, gapLen * 7f) * dt / gapLen);
        Vector3 step = pos - lastDrawn;
        step.y = 0f;
        float speed = step.magnitude / dt;
        if (speed > 40f) speed = 0f;   // teletransporte
        moveAnim = Mathf.Lerp(moveAnim, Mathf.Clamp01(speed / 7f), 1f - Mathf.Exp(-dt * 12f));
        rig.SetMove(moveAnim);
        transform.position = lastDrawn = pos;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, rot, 0), 1f - Mathf.Exp(-dt * 16f));
    }
}

/// <summary>Bocadillo de texto sobre un personaje: aparece con un pequeño rebote y se desvanece solo.</summary>
public class SpeechBubble : MonoBehaviour
{
    float t, life = 3.6f;
    Renderer back, label;

    public static void Show(Transform anchor, string text, float height = 4.3f)
    {
        var old = anchor.Find("Bocadillo");
        if (old != null) Destroy(old.gameObject);
        var go = new GameObject("Bocadillo");
        go.transform.SetParent(anchor, false);
        go.transform.localPosition = new Vector3(0, height, 0);
        go.AddComponent<Billboard>();
        var b = go.AddComponent<SpeechBubble>();
        float width = Mathf.Max(1.6f, text.Length * 0.165f + 0.7f);
        b.back = Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), go.transform, "Fondo", new Vector3(0, 0, 0.03f), new Vector3(width, 0.72f, 1f),
                          Mat.DecalInstance(new Color(1f, 1f, 1f, 0.94f), Mat.Solid)).GetComponent<Renderer>();
        Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), go.transform, "Pico", new Vector3(0, -0.4f, 0.03f), new Vector3(0.3f, 0.3f, 1f),
                 Mat.DecalInstance(new Color(1f, 1f, 1f, 0.94f), Mat.Solid), new Vector3(0, 0, 45f));
        var tm = Geo.Label(go.transform, text, Vector3.zero, 0.06f, new Color(0.08f, 0.1f, 0.18f));
        tm.fontStyle = FontStyle.Bold;
        b.label = tm.GetComponent<Renderer>();
        go.transform.localScale = Vector3.zero;
    }

    void LateUpdate()
    {
        t += Time.deltaTime;
        float inK = Mathf.Clamp01(t / 0.18f), outK = Mathf.Clamp01((life - t) / 0.25f);
        float pop = inK < 1f ? 1.15f * inK : 1f + 0.15f * Mathf.Clamp01(1f - (t - 0.18f) / 0.12f);
        transform.localScale = Vector3.one * pop * outK / Mathf.Max(0.01f, transform.parent.lossyScale.x);
        // El fondo sigue al texto, que se oculta si la cámara está pegada o muy lejos
        if (back != null && label != null) back.enabled = label.enabled;
        if (t >= life) Destroy(gameObject);
    }
}
