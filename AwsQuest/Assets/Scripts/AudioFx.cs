using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Audio del juego, todo sintetizado por código: efectos y música (un tema por región del mapa, uno de aldea,
/// uno de batalla, el de jefe y el del jefe final).
/// Las voces (si existen) se cargan de Resources/Voice.
/// </summary>
public class AudioFx : MonoBehaviour
{
    public static AudioFx I { get; private set; }
    public static bool SoundOn = true, MusicOn = true;

    const int Rate = 22050;
    AudioSource sfx, voice;
    AudioSource[] music = new AudioSource[2];
    int activeMusic;
    string currentTrack = "", wantTrack = "";
    static readonly object gate = new object();
    static readonly Dictionary<string, float[]> composed = new Dictionary<string, float[]>();
    static readonly HashSet<string> composing = new HashSet<string>();
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, AudioClip> tracks = new Dictionary<string, AudioClip>();
    float musicVolume = 0.32f;

    void Awake()
    {
        I = this;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        for (int i = 0; i < 2; i++)
        {
            music[i] = gameObject.AddComponent<AudioSource>();
            music[i].loop = true;
            music[i].playOnAwake = false;
            music[i].volume = 0f;
        }
        SoundOn = PlayerPrefs.GetInt("sound", 1) == 1;
        MusicOn = PlayerPrefs.GetInt("music", 1) == 1;
    }

    // ------------------------------------------------------------------ Efectos

    public static void Play(string name, float volume = 1f)
    {
        if (I == null || !SoundOn) return;
        AudioClip c;
        if (!I.clips.TryGetValue(name, out c))
        {
            c = I.MakeSfx(name);
            I.clips[name] = c;
        }
        I.sfx.PlayOneShot(c, volume * 0.8f);
    }

    public static void Click() { Play("click", 0.5f); }
    public static void Correct() { Play("correct"); }
    public static void Wrong() { Play("wrong"); }
    public static void Victory() { Play("victory"); }
    public static void Defeat() { Play("defeat"); }
    public static void LevelUp() { Play("levelup"); }

    /// <summary>Reproduce una voz grabada (Resources/Voice/clave). Devuelve false si no existe.</summary>
    public static bool Voice(string key)
    {
        if (I == null || !SoundOn || string.IsNullOrEmpty(key)) return false;
        var clip = Resources.Load<AudioClip>("Voice/" + key);
        if (clip == null) return false;
        I.voice.Stop();
        I.voice.clip = clip;
        I.voice.volume = 1f;
        I.voice.Play();
        return true;
    }

    AudioSource babble;

    /// <summary>"Voz" sintetizada tipo balbuceo para los diálogos sin grabación (cada personaje con su tono).</summary>
    public static void Babble(float pitch)
    {
        if (I == null || !SoundOn) return;
        if (I.babble == null) { I.babble = I.gameObject.AddComponent<AudioSource>(); I.babble.playOnAwake = false; }
        AudioClip c;
        if (!I.clips.TryGetValue("babble", out c))
        {
            int n = (int)(Rate * 0.075f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Sin(Mathf.PI * i / n);
                float f = 190f;
                data[i] = env * (Mathf.Sin(2 * Mathf.PI * f * t) * 0.55f + Mathf.Sin(2 * Mathf.PI * f * 2.6f * t) * 0.3f
                                 + Mathf.Sin(2 * Mathf.PI * f * 4.1f * t) * 0.12f) * 0.6f;
            }
            c = AudioClip.Create("babble", n, 1, Rate, false);
            c.SetData(data, 0);
            I.clips["babble"] = c;
        }
        I.babble.pitch = pitch * Random.Range(0.9f, 1.12f);
        I.babble.PlayOneShot(c, 0.55f);
    }

    public static void StopVoice() { if (I != null) { I.voice.Stop(); voicePaused = false; } }
    public static bool VoicePaused { get { return voicePaused; } }
    public static bool VoicePlaying { get { return I != null && (I.voice.isPlaying || voicePaused); } }
    static bool voicePaused;

    public static void PauseVoice(bool pause)
    {
        if (I == null || I.voice.clip == null) return;
        if (pause && I.voice.isPlaying) { I.voice.Pause(); voicePaused = true; }
        else if (!pause && voicePaused) { I.voice.UnPause(); voicePaused = false; }
    }
    public static float VoiceLength { get { return I != null && I.voice.clip != null ? I.voice.clip.length : 0f; } }
    public static float VoiceTime
    {
        get { return I != null && I.voice.clip != null ? I.voice.time : 0f; }
        set { if (I != null && I.voice.clip != null) I.voice.time = Mathf.Clamp(value, 0f, I.voice.clip.length - 0.05f); }
    }

    AudioClip MakeSfx(string name)
    {
        switch (name)
        {
            case "click": return Tone(name, 0.05f, 880, 880, 0.3f, Wave.Square);
            case "swing": return Noise(name, 0.12f, 0.35f, 2500f, 600f);
            case "spin": return Noise(name, 0.25f, 0.4f, 1800f, 500f);
            case "dodge": return Noise(name, 0.2f, 0.3f, 1200f, 300f);
            case "hit": return Mix(name, Tone("a", 0.1f, 220, 80, 0.5f, Wave.Square), Noise("b", 0.08f, 0.5f, 3000f, 800f));
            case "hurt": return Tone(name, 0.18f, 300, 120, 0.45f, Wave.Square);
            case "kill": return Seq(name, 0.06f, 0.35f, Wave.Square, 660, 880, 1320);
            case "shoot": return Tone(name, 0.12f, 900, 300, 0.35f, Wave.Square);
            case "shoot_enemy": return Tone(name, 0.14f, 500, 200, 0.3f, Wave.Saw);
            case "zap": return Mix(name, Noise("a", 0.25f, 0.5f, 6000f, 2000f), Tone("b", 0.25f, 1400, 200, 0.3f, Wave.Saw));
            case "slam": return Mix(name, Tone("a", 0.45f, 120, 35, 0.8f, Wave.Sine), Noise("b", 0.4f, 0.5f, 800f, 100f));
            case "magic": return Seq(name, 0.07f, 0.3f, Wave.Sine, 523, 784, 1047, 1568);
            case "blink": return Tone(name, 0.2f, 400, 1800, 0.35f, Wave.Sine);
            case "shield": return Seq(name, 0.08f, 0.35f, Wave.Square, 392, 523, 784);
            case "heal": return Seq(name, 0.09f, 0.35f, Wave.Sine, 523, 659, 784, 1047);
            case "summon": return Tone(name, 0.5f, 90, 260, 0.45f, Wave.Saw);
            case "roar": return Mix(name, Tone("a", 0.6f, 160, 60, 0.6f, Wave.Saw), Noise("b", 0.6f, 0.4f, 900f, 200f));
            case "boss_down": return Seq(name, 0.16f, 0.45f, Wave.Square, 392, 523, 659, 784, 1047);
            case "error": return Seq(name, 0.1f, 0.35f, Wave.Square, 220, 165);
            case "correct": return Seq(name, 0.09f, 0.4f, Wave.Square, 659, 988);
            case "wrong": return Seq(name, 0.16f, 0.45f, Wave.Square, 196, 147);
            case "victory": return Seq(name, 0.11f, 0.4f, Wave.Square, 523, 659, 784, 1047);
            case "defeat": return Seq(name, 0.2f, 0.4f, Wave.Square, 392, 330, 262);
            case "levelup": return Seq(name, 0.08f, 0.4f, Wave.Square, 523, 784, 659, 1047, 1319);
            case "chest": return Seq(name, 0.07f, 0.35f, Wave.Sine, 784, 988, 1175, 1568, 2093);
            case "coin": return Seq(name, 0.05f, 0.3f, Wave.Square, 1319, 1760);
            case "quest": return Seq(name, 0.12f, 0.4f, Wave.Sine, 587, 740, 880, 1175);
            case "combo": return Seq(name, 0.06f, 0.45f, Wave.Saw, 523, 659, 784, 1047, 1319, 1568);
            case "idea": return Seq(name, 0.07f, 0.4f, Wave.Sine, 1047, 1319, 1568, 2093);
            case "open": return Tone(name, 0.15f, 300, 600, 0.3f, Wave.Sine);
            case "step": return Noise(name, 0.05f, 0.15f, 600f, 200f);
            default: return Tone(name, 0.05f, 880, 880, 0.3f, Wave.Square);
        }
    }

    enum Wave { Sine, Square, Saw }

    static float Osc(Wave w, float phase)
    {
        float s = Mathf.Sin(phase);
        switch (w)
        {
            case Wave.Square: return Mathf.Clamp(s * 3f, -1f, 1f) * 0.6f + s * 0.4f;
            case Wave.Saw: return (Mathf.Repeat(phase / (2f * Mathf.PI), 1f) * 2f - 1f) * 0.7f;
            default: return s;
        }
    }

    static AudioClip Make(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip Tone(string name, float len, float f0, float f1, float vol, Wave w)
    {
        int n = Mathf.RoundToInt(len * Rate);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / Rate;
            float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - t);
            d[i] = Osc(w, phase) * env * vol;
        }
        return Make(name, d);
    }

    static AudioClip Noise(string name, float len, float vol, float cutStart, float cutEnd)
    {
        int n = Mathf.RoundToInt(len * Rate);
        var d = new float[n];
        float y = 0f;
        var rng = new System.Random(name.GetHashCode());
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float a = Mathf.Clamp01(2f * Mathf.PI * Mathf.Lerp(cutStart, cutEnd, t) / Rate);
            y += a * ((float)rng.NextDouble() * 2f - 1f - y);
            d[i] = y * (1f - t) * vol * 1.6f;
        }
        return Make(name, d);
    }

    static AudioClip Seq(string name, float noteLen, float vol, Wave w, params float[] freqs)
    {
        int per = Mathf.RoundToInt(noteLen * Rate);
        var d = new float[per * freqs.Length + per * 2];
        for (int k = 0; k < freqs.Length; k++)
        {
            float phase = 0f;
            for (int i = 0; i < per * 3 && k * per + i < d.Length; i++)
            {
                phase += 2f * Mathf.PI * freqs[k] / Rate;
                float env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Exp(-i / (per * 0.9f));
                d[k * per + i] += Osc(w, phase) * env * vol * 0.7f;
            }
        }
        return Make(name, d);
    }

    static AudioClip Mix(string name, AudioClip a, AudioClip b)
    {
        int n = Mathf.Max(a.samples, b.samples);
        var da = new float[a.samples];
        var db = new float[b.samples];
        a.GetData(da, 0);
        b.GetData(db, 0);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = (i < da.Length ? da[i] : 0f) + (i < db.Length ? db[i] : 0f);
        return Make(name, d);
    }

    // ------------------------------------------------------------------ Música

    /// <summary>
    /// Pide una pista: village, explore, forest, lake, peaks, citadel, fortress, battle, boss o final. La pista se
    /// compone en segundo plano la primera vez (sin tirones) y entra con un fundido en cuanto está lista.
    /// </summary>
    public static void Music(string track)
    {
        if (I == null) return;
        I.wantTrack = track;
    }

    /// <summary>Deja compuestas de antemano las pistas que tienen que entrar al instante (la de batalla).</summary>
    public static void Prepare(string track)
    {
        if (I != null && !I.tracks.ContainsKey(track)) I.Compose(track);
    }

    static float[] Synth(string track)
    {
        switch (track)
        {
            case "boss": return BossTheme(false);
            case "final": return BossTheme(true);
            case "village": return Exploration(true);
            case "explore": return Exploration(false);
            default: return RegionTheme(track);
        }
    }

    void Compose(string track)
    {
        lock (gate)
        {
            if (composed.ContainsKey(track) || composing.Contains(track)) return;
            composing.Add(track);
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        // En la web no hay hilos: se compone en el momento
        var data = Synth(track);
        lock (gate) { composed[track] = data; composing.Remove(track); }
#else
        var thread = new System.Threading.Thread(() =>
        {
            float[] data = null;
            try { data = Synth(track); } catch (System.Exception) { }
            lock (gate) { if (data != null) composed[track] = data; composing.Remove(track); }
        });
        thread.IsBackground = true;
        thread.Priority = System.Threading.ThreadPriority.BelowNormal;
        thread.Start();
#endif
    }

    void UpdateMusic()
    {
        if (string.IsNullOrEmpty(wantTrack)) return;
        // Pistas recién compuestas: pasan a ser clips (solo se puede en el hilo principal)
        if (composed.Count > 0)
            lock (gate)
            {
                foreach (var kv in composed) tracks[kv.Key] = Make(kv.Key, kv.Value);
                composed.Clear();
            }
        if (wantTrack == currentTrack) return;
        AudioClip clip;
        if (!tracks.TryGetValue(wantTrack, out clip)) { Compose(wantTrack); return; }
        currentTrack = wantTrack;
        activeMusic = 1 - activeMusic;
        var src = music[activeMusic];
        src.clip = clip;
        src.volume = 0f;
        src.Play();
    }

    public static void RefreshSettings()
    {
        PlayerPrefs.SetInt("sound", SoundOn ? 1 : 0);
        PlayerPrefs.SetInt("music", MusicOn ? 1 : 0);
    }

    void Update()
    {
        UpdateMusic();
        for (int i = 0; i < 2; i++)
        {
            float target = (i == activeMusic && MusicOn) ? musicVolume : 0f;
            // La batalla entra deprisa; el resto, con un fundido tranquilo
            music[i].volume = Mathf.MoveTowards(music[i].volume, target, Time.unscaledDeltaTime * (currentTrack == "battle" ? 0.7f : 0.3f));
            if (music[i].volume <= 0f && i != activeMusic && music[i].isPlaying) music[i].Stop();
        }
        // Bajar la música mientras habla una voz
        musicVolume = voice.isPlaying ? 0.14f : 0.32f;
    }

    static float Midi(int n) { return 440f * Mathf.Pow(2f, (n - 69) / 12f); }

    static void AddNote(float[] d, float start, float len, float freq, float vol, int instrument)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt(len * Rate);
        float phase = 0f, phase2 = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = (s0 + i) % d.Length;
            float t = (float)i / Rate;
            float env;
            float v;
            phase += 2f * Mathf.PI * freq / Rate;
            phase2 += 2f * Mathf.PI * freq * 1.006f / Rate;
            switch (instrument)
            {
                case 0: // pad
                    env = Mathf.Min(1f, t / 0.6f) * Mathf.Min(1f, (len - t) / 0.6f);
                    v = (Mathf.Sin(phase) + Mathf.Sin(phase2) * 0.7f + Mathf.Sin(phase * 2f) * 0.2f) * 0.4f;
                    break;
                case 1: // pluck / arpa
                    env = Mathf.Exp(-t * 5f) * Mathf.Min(1f, t / 0.003f);
                    v = Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.3f * Mathf.Exp(-t * 10f);
                    break;
                case 2: // bajo
                    env = Mathf.Exp(-t * 3f) * Mathf.Min(1f, t / 0.005f);
                    v = Mathf.Clamp(Mathf.Sin(phase) * 2f, -1f, 1f);
                    break;
                default: // melodía
                    env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * 2.2f);
                    v = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 3f) * 0.15f + Mathf.Sin(phase + Mathf.Sin(t * 30f) * 0.3f) * 0.2f;
                    break;
            }
            d[idx] += v * env * vol;
        }
    }

    static void AddDrum(float[] d, float start, int type, float vol, System.Random rng)
    {
        int s0 = Mathf.RoundToInt(start * Rate);
        int n = Mathf.RoundToInt((type == 0 ? 0.25f : type == 1 ? 0.18f : 0.05f) * Rate);
        float phase = 0f, y = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = (s0 + i) % d.Length;
            float t = (float)i / Rate;
            float v;
            if (type == 0) { phase += 2f * Mathf.PI * Mathf.Lerp(120f, 40f, t / 0.25f) / Rate; v = Mathf.Sin(phase) * Mathf.Exp(-t * 14f); }
            else if (type == 1) { y += 0.6f * ((float)rng.NextDouble() * 2f - 1f - y); v = y * Mathf.Exp(-t * 22f) * 1.2f; }
            else { v = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 80f) * 0.5f; }
            d[idx] += v * vol;
        }
    }

    static float[] Finish(string name, float[] d)
    {
        float peak = 0.001f;
        for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        float g = 0.9f / peak;
        for (int i = 0; i < d.Length; i++) d[i] = (float)System.Math.Tanh(d[i] * g * 1.2f) * 0.85f;
        return d;
    }

    /// <summary>
    /// Tema de una región o de batalla. Cada uno tiene su tonalidad, su tempo y su instrumentación:
    /// forest (Bosque de Cómputo), lake (Lago de Datos), peaks (Picos del Borde), citadel (Ciudadela IAM),
    /// fortress (Fortaleza Downtime) y battle (cuando te atacan los enemigos).
    /// </summary>
    static float[] RegionTheme(string id)
    {
        // Acordes (cuatro, dos compases cada vuelta), tempo, y cuánto pesa cada capa
        int[][] chords;
        float bpm, pad = 0.1f, arp = 0.07f, lead = 0.11f, bass = 0.16f, density = 0.75f;
        int drums = 0, leadOctave = 12, leadInst = 3, seed = 3, arpSteps = 8;
        switch (id)
        {
            case "forest":   // La menor, arpegios rápidos: instancias que nunca duermen
                chords = new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };
                bpm = 108f; arp = 0.09f; drums = 1; seed = 11; density = 0.7f;
                break;
            case "lake":     // Re mayor, lento y soñador: arpa y colchones, sin batería
                chords = new[] { new[] { 50, 54, 57 }, new[] { 47, 50, 54 }, new[] { 43, 47, 50 }, new[] { 45, 49, 52 } };
                bpm = 76f; pad = 0.14f; arp = 0.08f; lead = 0.09f; bass = 0.1f; seed = 21; density = 0.45f; arpSteps = 4; leadInst = 1;
                break;
            case "peaks":    // Sol mayor, brillante y con campanas: aire de montaña
                chords = new[] { new[] { 55, 59, 62 }, new[] { 50, 54, 57 }, new[] { 52, 55, 59 }, new[] { 48, 52, 55 } };
                bpm = 116f; arp = 0.06f; lead = 0.1f; drums = 1; leadOctave = 24; leadInst = 1; seed = 31; density = 0.8f;
                break;
            case "citadel":  // Do menor, marcha solemne con caja: nadie pasa sin permiso
                chords = new[] { new[] { 48, 51, 55 }, new[] { 44, 48, 51 }, new[] { 51, 55, 58 }, new[] { 46, 50, 53 } };
                bpm = 96f; pad = 0.12f; arp = 0.04f; drums = 3; seed = 41; density = 0.6f; bass = 0.2f;
                break;
            case "fortress": // Re menor grave y lento: latido de bombo y colchones oscuros
                chords = new[] { new[] { 38, 41, 45 }, new[] { 34, 38, 41 }, new[] { 31, 34, 38 }, new[] { 33, 37, 40 } };
                bpm = 84f; pad = 0.16f; arp = 0.035f; lead = 0.08f; drums = 4; leadOctave = 24; seed = 51; density = 0.4f; bass = 0.2f; arpSteps = 4;
                break;
            default:         // battle: Mi menor, rápido, bajo insistente y batería
                chords = new[] { new[] { 52, 55, 59 }, new[] { 48, 52, 55 }, new[] { 50, 54, 57 }, new[] { 47, 50, 54 } };
                bpm = 138f; pad = 0.06f; arp = 0.06f; lead = 0.12f; drums = 5; seed = 61; density = 0.85f; bass = 0.2f;
                break;
        }
        float beat = 60f / bpm;
        int bars = 8;
        var d = new float[Mathf.RoundToInt(bars * 4 * beat * Rate)];
        var rng = new System.Random(seed);
        int last = 1;
        for (int bar = 0; bar < bars; bar++)
        {
            var ch = chords[bar % 4];
            float t0 = bar * 4 * beat;
            foreach (int n in ch) AddNote(d, t0, 4 * beat, Midi(n + (id == "fortress" ? 12 : 0)), pad, 0);
            // Bajo: dos pulsos por compás (ocho en batalla)
            int pulses = drums == 5 ? 8 : 2;
            for (int k = 0; k < pulses; k++)
                AddNote(d, t0 + k * 4f * beat / pulses, 4f * beat / pulses, Midi(ch[0] - 12 + (drums == 5 && k % 4 == 3 ? 7 : 0)), bass * (k == 0 ? 1f : 0.8f), 2);
            // Arpegio
            for (int k = 0; k < arpSteps; k++)
            {
                int n = ch[(k + (bar % 2)) % 3] + 12 + (k >= arpSteps * 3 / 4 ? 12 : 0);
                AddNote(d, t0 + k * 4f * beat / arpSteps, beat, Midi(n), arp, 1);
            }
            // Melodía: notas del acorde con pasos cortos entre una y otra; entra a partir del segundo compás
            if (bar >= 1)
                for (int k = 0; k < 4; k++)
                {
                    if (rng.NextDouble() > density) continue;
                    last = Mathf.Clamp(last + rng.Next(-1, 2), 0, 4);
                    int note = ch[last % 3] + leadOctave + (last >= 3 ? 12 : 0);
                    bool longNote = rng.NextDouble() < 0.35;
                    AddNote(d, t0 + k * beat, beat * (longNote ? 2.2f : 1.3f), Midi(note), lead, leadInst);
                    if (longNote) k++;
                }
            // Batería
            for (int k = 0; k < 8; k++)
            {
                float t = t0 + k * beat / 2f;
                switch (drums)
                {
                    case 1: AddDrum(d, t, 2, k % 2 == 0 ? 0.13f : 0.08f, rng); if (k % 4 == 0) AddDrum(d, t, 0, 0.22f, rng); break;
                    case 3: if (k % 4 == 0) AddDrum(d, t, 0, 0.4f, rng); if (k % 4 == 2 || k == 7) AddDrum(d, t, 1, 0.28f, rng); break;
                    case 4: if (k == 0 || k == 3) AddDrum(d, t, 0, 0.5f, rng); break;
                    case 5:
                        if (k % 2 == 0) AddDrum(d, t, 0, 0.5f, rng);
                        if (k % 4 == 2) AddDrum(d, t, 1, 0.33f, rng);
                        AddDrum(d, t, 2, 0.16f, rng);
                        break;
                }
            }
        }
        return Finish(id, d);
    }

    /// <summary>Tema de exploración: acordes suaves, arpegio y melodía en Fa mayor.</summary>
    static float[] Exploration(bool village)
    {
        float bpm = village ? 92f : 100f;
        float beat = 60f / bpm;
        int bars = 8;
        float len = bars * 4 * beat;
        var d = new float[Mathf.RoundToInt(len * Rate)];
        // Fa - Do - Rem - Sib
        int[][] chords = { new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 } };
        int[] melody = { 72, 74, 76, 72, 79, 77, 76, 74, 72, 74, 76, 79, 81, 79, 77, 76, 74, 76, 77, 74, 72, 70, 69, 70, 72, 74, 72, 69, 67, 69, 72, -1 };
        var rng = new System.Random(5);
        for (int bar = 0; bar < bars; bar++)
        {
            var ch = chords[bar % 4];
            float t0 = bar * 4 * beat;
            foreach (int n in ch) AddNote(d, t0, 4 * beat, Midi(n), 0.1f, 0);
            AddNote(d, t0, 2 * beat, Midi(ch[0] - 12), 0.18f, 2);
            AddNote(d, t0 + 2 * beat, 2 * beat, Midi(ch[0] - 12), 0.14f, 2);
            for (int k = 0; k < 8; k++)
            {
                int n = ch[k % 3] + 12 + (k >= 6 ? 12 : 0);
                AddNote(d, t0 + k * beat / 2f, beat, Midi(n), village ? 0.08f : 0.07f, 1);
            }
            if (!village || bar >= 4)
                for (int k = 0; k < 4; k++)
                {
                    int m = melody[(bar * 4 + k) % melody.Length];
                    if (m > 0) AddNote(d, t0 + k * beat, beat * 1.4f, Midi(m), 0.11f, 3);
                }
            if (!village)
                for (int k = 0; k < 8; k++) AddDrum(d, t0 + k * beat / 2f, 2, 0.12f, rng);
        }
        return Finish(village ? "village" : "explore", d);
    }

    /// <summary>Tema de jefe (y versión épica para Lord Downtime): Re menor, bajo ostinato, batería y metales.</summary>
    static float[] BossTheme(bool final)
    {
        float bpm = final ? 156f : 144f;
        float beat = 60f / bpm;
        int bars = 8;
        float len = bars * 4 * beat;
        var d = new float[Mathf.RoundToInt(len * Rate)];
        int root = final ? 38 : 40; // Re o Mi
        int[] prog = { 0, 0, 3, 3, -2, -2, 1, -1 };
        int[] lead = { 12, 15, 17, 19, 17, 15, 12, 10, 12, 15, 19, 22, 24, 22, 19, 17 };
        var rng = new System.Random(9);
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            int r = root + prog[bar];
            for (int k = 0; k < 8; k++)
                AddNote(d, t0 + k * beat / 2f, beat / 2f, Midi(r + (k % 4 == 3 ? 7 : 0)), 0.2f, 2);
            AddNote(d, t0, 4 * beat, Midi(r + 24), 0.07f, 0);
            AddNote(d, t0, 4 * beat, Midi(r + 27), 0.07f, 0);
            AddNote(d, t0, 4 * beat, Midi(r + 31), 0.06f, 0);
            for (int k = 0; k < 4; k++)
            {
                AddDrum(d, t0 + k * beat, 0, 0.55f, rng);
                if (k % 2 == 1) AddDrum(d, t0 + k * beat, 1, 0.35f, rng);
                AddDrum(d, t0 + k * beat + beat / 2f, 2, 0.2f, rng);
                if (final) AddDrum(d, t0 + k * beat + beat * 0.75f, 0, 0.3f, rng);
            }
            if (bar >= 2)
                for (int k = 0; k < 2; k++)
                {
                    int m = lead[((bar - 2) * 2 + k) % lead.Length];
                    AddNote(d, t0 + k * 2 * beat, beat * 1.8f, Midi(r + 24 + m - 12), 0.12f, 3);
                }
        }
        return Finish(final ? "final" : "boss", d);
    }
}
