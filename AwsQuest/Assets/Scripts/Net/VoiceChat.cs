using System;
using UnityEngine;

/// <summary>
/// Chat de voz por proximidad. Al abrir el micrófono, la voz se comprime (8 kHz, ley μ) y viaja en trozos de
/// un cuarto de segundo por el mismo WebSocket del multijugador. Cada juego la reproduce en 3D desde el Cody
/// del que habla: cerca se oye fuerte y se va perdiendo con la distancia hasta desaparecer.
/// </summary>
public class VoiceChat : MonoBehaviour
{
    public static VoiceChat I { get; private set; }
    public const int Rate = 8000, Chunk = 2000;
    /// <summary>Distancia a la que la voz deja de oírse.</summary>
    public const float Range = 45f;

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
        if (Game.I != null) Game.I.Toast("En la versión web puedes oír a los demás; para hablar usa la app de Android.");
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
        closeAt = Time.unscaledTime + 60f;
        if (Game.I != null) Game.I.Toast("Micrófono abierto: te oyen los jugadores que estén cerca. Toca otra vez para cerrarlo.");
#endif
    }

    public void StopTalking()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (Talking) Microphone.End(device);
        mic = null;
#endif
        Talking = false;
        Level = 0f;
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    AudioClip mic;
    string device;
    int readPos;
    float closeAt;
    float[] raw;
    readonly float[] chunk = new float[Chunk];

    void Update()
    {
        if (!Talking || mic == null) return;
        if (Time.unscaledTime > closeAt || Net.I == null || !Net.I.IsConnected || Player.I == null)
        {
            StopTalking();
            if (Game.I != null) Game.I.Toast("Micrófono cerrado");
            return;
        }
        // Si el dispositivo no graba a 8 kHz, se toma una muestra de cada varias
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
            float peak = 0f;
            for (int i = 0; i < Chunk; i++)
            {
                float v = Mathf.Clamp(raw[i * need / Chunk] * 2.2f, -1f, 1f);
                chunk[i] = v;
                if (Mathf.Abs(v) > peak) peak = Mathf.Abs(v);
            }
            Level = peak;
            // No se envía el silencio ni se habla al vacío: solo si hay alguien al alcance de la voz
            if (peak < 0.03f || Net.I.NearbyTeammate(Player.I.transform.position, Range) == null) continue;
            Net.I.SendVoice(Convert.ToBase64String(Encode(chunk, Chunk)));
        }
    }
#endif
}
