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
        public float x, z, r;
        public int a, e, l, c, k, w, m, goal, total, players;
        public RoomInfo[] list;
    }

    // ------------------------------------------------------------------ Salas
    public static readonly string[] Rooms = { "nubaria-1", "nubaria-2", "nubaria-3", "nubaria-4" };
    public string Room { get; private set; }
    public int RoomPlayers { get; private set; }
    public RoomInfo[] RoomList = new RoomInfo[0];
    public bool IsConnected { get { return connected; } }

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
    bool connected, connecting, sending;
    float reconnectTimer, lastSend;
    Vector3 lastPos;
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
            rp.Receive(m.n, m.l, new Vector3(m.x, 0, m.z), m.r, m.a, m.e, m.w, m.m);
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
        bool moved = Vector3.Distance(p.transform.position, lastPos) > 0.25f;
        // Arma y armaduras, para que los demás te vean tal como vas equipado
        var sv = Game.I.save;
        int weapon = 0, armor = 0;
        for (int i = 0; i < Weapons.All.Length; i++) if (Weapons.All[i].id == sv.weapon) weapon = i;
        for (int i = 0; i < Story.Armors.Length; i++) if (sv.armors.Contains(Story.Armors[i].id)) armor |= 1 << i;
        int gear = weapon * 1000 + armor;
        // Cada mensaje cuesta (API Gateway cobra por mensaje y lo reenvía a toda la sala):
        // a solas basta un latido cada 3 s; acompañado, 8 envíos por segundo como mucho
        // (el movimiento de los demás se suaviza al recibirlo, así que no se nota).
        if (!force)
        {
            float since = Time.unscaledTime - lastSend;
            bool changed = moved || anim != lastAnim || emote != lastEmote || gear != lastGear;
            bool alone = RoomPlayers <= 1 && others.Count == 0;
            if (since < (alone || !changed ? 3f : 0.12f)) return;
        }
        lastGear = gear;
        lastPos = p.transform.position;
        lastAnim = anim;
        lastEmote = emote;
        lastSend = Time.unscaledTime;
        var m = new Msg
        {
            action = "move", n = LeaderboardUI.PlayerName, x = Mathf.Round(p.transform.position.x * 10f) / 10f, z = Mathf.Round(p.transform.position.z * 10f) / 10f,
            r = Mathf.Round(p.transform.eulerAngles.y), a = anim, e = emote, l = Game.I.save.level, c = ColorIndex, w = weapon, m = armor, room = Room
        };
        Send(JsonUtility.ToJson(m));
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
            while (outbox.Count > 0 && ws.State == WebSocketState.Open)
            {
                var bytes = Encoding.UTF8.GetBytes(outbox.Dequeue());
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
    TextMesh tag;
    Vector3 target;
    float targetRot;
    int anim, emote = -1;

    public static RemotePlayer Create(string name, Color color)
    {
        var go = new GameObject("Jugador " + name);
        var rp = go.AddComponent<RemotePlayer>();
        rp.rig = Cody.Build(go.transform, color);
        rp.tag = Geo.Label(go.transform, name, new Vector3(0, 3.4f, 0), 0.08f, color);
        rp.tag.fontStyle = FontStyle.Bold;
        rp.lastSeen = Time.unscaledTime;
        return rp;
    }

    public void Snap(Vector3 p)
    {
        target = World.Ground(p.x, p.z);
        transform.position = target;
    }

    public void Receive(string name, int level, Vector3 pos, float rot, int a, int e, int w, int m)
    {
        lastSeen = Time.unscaledTime;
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
        target = World.Ground(pos.x, pos.z);
        targetRot = rot;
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
        if (a == (int)Cody.State.Attack) rig.PlayAttack(UnityEngine.Random.Range(0, 3));
        else if (a == (int)Cody.State.Cast) rig.PlayCast();
        else if (a == (int)Cody.State.Dodge) rig.PlayDodge();
    }

    // ------------------------------------------------------------------ Voz por proximidad
    AudioSource voice;
    AudioClip ring;
    int writePos;
    float lastVoice = -10f;
    const int RingLen = VoiceChat.Rate * 2;
    static readonly float[] Silence = new float[VoiceChat.Chunk * 2];

    public bool Speaking { get { return Time.unscaledTime - lastVoice < 0.7f; } }

    /// <summary>Reproduce un trozo de voz desde este Cody, en 3D: el volumen cae con la distancia.</summary>
    public void Voice(string data)
    {
        if (string.IsNullOrEmpty(data) || !AudioFx.SoundOn) return;
        byte[] bytes;
        try { bytes = System.Convert.FromBase64String(data); }
        catch (System.FormatException) { return; }
        if (bytes.Length == 0 || bytes.Length > RingLen / 2) return;
        var samples = VoiceChat.Decode(bytes);
        if (voice == null)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 6f;
            voice.maxDistance = VoiceChat.Range;
            voice.dopplerLevel = 0f;
            voice.playOnAwake = false;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        // En el navegador cada trozo se reproduce como un sonido suelto
        var clip = AudioClip.Create("voz", samples.Length, 1, VoiceChat.Rate, false);
        clip.SetData(samples, 0);
        voice.PlayOneShot(clip);
        Destroy(clip, 2f);
#else
        // Búfer circular con un cuarto de segundo de colchón para absorber los retrasos de la red
        if (ring == null)
        {
            ring = AudioClip.Create("voz", RingLen, 1, VoiceChat.Rate, false);
            voice.clip = ring;
            voice.loop = true;
        }
        bool idle = !voice.isPlaying;
        if (idle)
        {
            ring.SetData(new float[RingLen], 0);
            voice.timeSamples = 0;
            writePos = VoiceChat.Chunk;
        }
        else
        {
            int ahead = (writePos - voice.timeSamples + RingLen) % RingLen;
            if (ahead < 400 || ahead > RingLen - 4000) writePos = (voice.timeSamples + VoiceChat.Chunk) % RingLen;
        }
        ring.SetData(samples, writePos);
        writePos = (writePos + samples.Length) % RingLen;
        ring.SetData(Silence, writePos);   // silencio por delante: si la voz se corta no se repite lo anterior
        if (idle) voice.Play();
#endif
        lastVoice = Time.unscaledTime;
    }

    void Update()
    {
        if (voice != null && voice.isPlaying && voice.loop && Time.unscaledTime - lastVoice > 0.9f) voice.Stop();
        if (tag != null) tag.color = Speaking ? new Color(1f, 0.95f, 0.3f) : Tint;
        Vector3 before = transform.position;
        transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * 8f);
        float speed = (transform.position - before).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        rig.SetMove(Mathf.Clamp01(speed / 7f));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, targetRot, 0), Time.deltaTime * 8f);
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
