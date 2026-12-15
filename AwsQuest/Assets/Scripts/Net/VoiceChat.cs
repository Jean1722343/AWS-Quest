using System;
using UnityEngine;

/// <summary>
/// Chat de voz por proximidad. Al abrir el micrófono, la voz se comprime (16 kHz, ley μ) y viaja en trozos de
/// un cuarto de segundo por el mismo WebSocket del multijugador. Solo se envía cuando hay voz (puerta de ruido),
/// con ganancia automática, y la puerta se endurece mientras suena otro jugador para no devolverle su propia voz. Cada juego la reproduce en 3D desde el Cody
/// del que habla: cerca se oye fuerte y se va perdiendo con la distancia hasta desaparecer.
/// </summary>
public class VoiceChat : MonoBehaviour
{
    public static VoiceChat I { get; private set; }
    public const int Rate = 16000, Chunk = 4000;
    /// <summary>Distancia a la que la voz deja de oírse.</summary>
    public const float Range = 45f;

    /// <summary>
    /// Modo del micrófono. Seguido: se envía todo lo que capta, así la voz suena continua y natural.
    /// Por voz: solo se envía cuando hablas (corta los silencios; gasta menos datos, pero puede sonar entrecortado).
    /// </summary>
    public static bool Continuous
    {
        get { return PlayerPrefs.GetInt("voicemode", 1) == 1; }
        set { PlayerPrefs.SetInt("voicemode", value ? 1 : 0); }
    }

    public bool Talking { get; private set; }
    /// <summary>Volumen del micrófono ahora mismo (0 a 1), para el botón.</summary>
    public float Level { get; private set; }

    void Awake() { I = this; }
    void OnDestroy() { StopTalking(); if (I == this) I = null; }

    // ------------------------------------------------------------------ Ley μ: un byte por muestra

    public static byte[] Encode(float[] samples, int count)
    {
        var data = new byte[count];
        for (int i = 0; i < count; i++)
        {
            float v = Mathf.Clamp(samples[i], -1f, 1f);
            float y = Mathf.Log(1f + 255f * Mathf.Abs(v)) / Mathf.Log(256f);
            data[i] = (byte)((v < 0f ? 0 : 128) + Mathf.RoundToInt(y * 127f));
        }
        return data;
    }

    public static float[] Decode(byte[] data)
    {
        var samples = new float[data.Length];
        for (int i = 0; i < data.Length; i++)
        {
            float y = (data[i] & 127) / 127f;
            float x = (Mathf.Pow(256f, y) - 1f) / 255f;
            samples[i] = (data[i] & 128) != 0 ? x : -x;
        }
        return samples;
    }

    // ------------------------------------------------------------------ Micrófono

    public void Toggle()
    {
        if (Talking) { StopTalking(); if (Game.I != null) Game.I.Toast("Micrófono cerrado"); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Net.I == null || !Net.I.IsConnected) { if (Game.I != null) Game.I.Toast("Sin conexión con el multijugador."); return; }
        if (opening) return;
        opening = true;
        if (VoiceMicStart(gameObject.name, "OnWebMic") == 0)
        {
            opening = false;
            if (Game.I != null) Game.I.Toast("Este navegador no deja usar el micrófono.");
            return;
        }
        if (Game.I != null) Game.I.Toast("Permite el micrófono en el aviso del navegador para hablar.");
#else
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            if (Game.I != null) Game.I.Toast("Da permiso al micrófono y vuelve a tocar el botón para hablar.");
            return;
        }
#endif
        if (Net.I == null || !Net.I.IsConnected) { if (Game.I != null) Game.I.Toast("Sin conexión con el multijugador."); return; }
        if (Microphone.devices.Length == 0) { if (Game.I != null) Game.I.Toast("No se encontró ningún micrófono."); return; }
        device = Microphone.devices[0];
        mic = Microphone.Start(device, true, 2, Rate);
        if (mic == null) { if (Game.I != null) Game.I.Toast("No se pudo abrir el micrófono."); return; }
        readPos = 0;
        Talking = true;
        lastHeard = Time.unscaledTime;
        gain = lastGain = 2f;
        hang = 0;
        hpIn = hpOut = 0f;
        if (Game.I != null) Game.I.Toast("Micrófono abierto (" + (Continuous ? "seguido" : "por voz") + "): te oyen los jugadores que estén cerca. Toca otra vez para cerrarlo.");
#endif
    }

    public void StopTalking()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Talking || opening) VoiceMicStop();
        opening = false;
#else
        if (Talking) Microphone.End(device);
        mic = null;
#endif
        Talking = false;
        Level = 0f;
    }

    float lastHeard, gain = 2f, lastGain = 2f, hpIn, hpOut, noise = 0.004f;
    int hang;
    float[] raw;
    readonly float[] chunk = new float[Chunk];

#if UNITY_WEBGL && !UNITY_EDITOR
    // En el navegador no existe el micrófono de Unity: lo abre el propio navegador (getUserMedia) y nos pasa
    // la voz ya a 16 kHz en trozos de un cuarto de segundo (ver Plugins/WebGL/WebSocketBridge.jslib)
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int VoiceMicStart(string obj, string method);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void VoiceMicStop();
    bool opening;
#else
    AudioClip mic;
    string device;
    int readPos;
#endif

    /// <summary>Mensajes del micrófono del navegador: «OK» al abrirse, «ERR:motivo» si no se pudo, o un trozo de voz.</summary>
    public void OnWebMic(string msg)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (msg == "OK")
        {
            opening = false;
            Talking = true;
            lastHeard = Time.unscaledTime;
            gain = lastGain = 2f;
            hang = 0;
            hpIn = hpOut = 0f;
            if (Game.I != null) Game.I.Toast("Micrófono abierto (" + (Continuous ? "seguido" : "por voz") + "): te oyen los jugadores que estén cerca. Pulsa otra vez para cerrarlo.");
            return;
        }
        if (msg.StartsWith("ERR:"))
        {
            opening = false;
            Talking = false;
            Level = 0f;
            if (Game.I != null) Game.I.Toast(msg.Contains("NotAllowed") ? "El navegador no tiene permiso para el micrófono: actívalo en el candado de la barra de direcciones y vuelve a pulsar."
                : msg.Contains("NotFound") ? "No se encontró ningún micrófono." : "No se pudo abrir el micrófono.");
            return;
        }
        if (!Talking || Net.I == null || !Net.I.IsConnected || Player.I == null) return;
        byte[] pcm;
        try { pcm = Convert.FromBase64String(msg); } catch (Exception) { return; }
        if (pcm.Length < Chunk * 2) return;
        if (raw == null || raw.Length != Chunk) raw = new float[Chunk];
        for (int i = 0; i < Chunk; i++) raw[i] = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8)) / 32768f;
        Process(Chunk);
#endif
    }

    void Update()
    {
        if (!Talking) return;
        // Se cierra solo tras tres minutos sin oír nada (para no gastar batería), no a mitad de una conversación
        if (Time.unscaledTime - lastHeard > 180f || Net.I == null || !Net.I.IsConnected || Player.I == null)
        {
            StopTalking();
            if (Game.I != null) Game.I.Toast("Micrófono cerrado");
            return;
        }
#if !UNITY_WEBGL || UNITY_EDITOR
        if (mic == null) return;
        // Si el dispositivo no graba a 16 kHz, se reduce al vuelo
        int srcRate = Mathf.Max(Rate, mic.frequency);
        int need = Chunk * srcRate / Rate;
        if (need > mic.samples) return;
        if (raw == null || raw.Length != need) raw = new float[need];
        int available = (Microphone.GetPosition(device) - readPos + mic.samples) % mic.samples;
        while (available >= need)
        {
            mic.GetData(raw, readPos);
            readPos = (readPos + need) % mic.samples;
            available -= need;
            Process(need);
        }
#endif
    }

    /// <summary>Limpia, nivela, comprime y envía un cuarto de segundo de voz que está en «raw» (need muestras).</summary>
    void Process(int need)
    {
        float peak = 0f;
        for (int i = 0; i < Chunk; i++)
        {
            // Si el micrófono graba a más de 16 kHz se promedian las muestras de cada tramo: antes se cogía una
            // de cada varias y los agudos se colaban como un siseo metálico (aliasing)
            int a = (int)((long)i * need / Chunk), b = (int)((long)(i + 1) * need / Chunk);
            if (b <= a) b = a + 1;
            float x = 0f;
            for (int k = a; k < b; k++) x += raw[k];
            x /= b - a;
            // Filtro de graves: quita el zumbido y el desplazamiento de continua del micrófono (por debajo de ~90 Hz)
            float v = x - hpIn + 0.965f * hpOut;
            hpIn = x;
            hpOut = v;
            chunk[i] = v;
            if (Mathf.Abs(v) > peak) peak = Mathf.Abs(v);
        }
        // Ruido de fondo del sitio: se aprende de los trozos sin voz y sube el listón de lo que cuenta como voz
        if (peak < noise * 3f) noise = Mathf.Clamp(Mathf.Lerp(noise, peak, 0.1f), 0.001f, 0.03f);
        // Puerta de ruido: el silencio y el ruido de fondo no se envían. Mientras suena otro jugador por el
        // altavoz hace falta hablar más fuerte para abrirla (si no, le llegaría su propia voz de vuelta).
        bool echo = Net.I.SomeoneSpeaking;
        float gate = Mathf.Max(echo ? 0.1f : 0.022f, noise * 3f);
        bool voiced = peak > gate;
        if (voiced) { hang = 2; lastHeard = Time.unscaledTime; }
        else if (Continuous && !echo) { if (peak > 0.012f) lastHeard = Time.unscaledTime; }   // modo seguido: se envía también el silencio
        else if (hang > 0) hang--;   // medio segundo más tras la voz, para no cortar el final de las palabras
        else { Level = 0f; lastGain = gain; return; }
        // Ganancia automática: la voz floja se sube y la fuerte no satura. Cambia poco a poco dentro del trozo,
        // para que no se oiga un escalón de volumen entre un cuarto de segundo y el siguiente.
        if (voiced)
        {
            // Baja rápido si la voz viene fuerte (para no saturar) y sube despacio (para no bombear el ruido entre palabras)
            float want = Mathf.Clamp(0.6f / peak, 1f, 6f);
            gain = Mathf.Lerp(gain, want, want < gain ? 0.7f : 0.2f);
        }
        // Entre palabras (modo seguido) el fondo se deja bajo en vez de amplificarlo: menos soplido
        float use = voiced || hang > 0 ? gain : Mathf.Min(gain, 1f) * 0.5f;
        for (int i = 0; i < Chunk; i++)
        {
            float v = chunk[i] * Mathf.Lerp(lastGain, use, (float)i / Chunk);
            // Limitador suave: los picos se redondean en vez de recortarse (el recorte suena a voz rota)
            float m = Mathf.Abs(v);
            if (m > 0.7f) v = Mathf.Sign(v) * (0.7f + 0.3f * (1f - Mathf.Exp(-(m - 0.7f) / 0.3f)));
            chunk[i] = v;
        }
        lastGain = use;
        Level = Mathf.Clamp01(peak * gain);
        // Tampoco se habla al vacío: solo si hay alguien al alcance de la voz
        if (Net.I.NearbyTeammate(Player.I.transform.position, Range) == null) return;
        Net.I.SendVoice(Convert.ToBase64String(Encode(chunk, Chunk)));
    }
}
