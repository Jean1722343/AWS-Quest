using UnityEngine;

/// <summary>Efectos de sonido sintetizados por código (no hacen falta archivos de audio).</summary>
public class AudioFx : MonoBehaviour
{
    public static AudioFx I { get; private set; }

    const int Rate = 44100;
    AudioSource source;
    AudioClip click, correct, wrong, victory, defeat, levelUp;

    void Awake()
    {
        I = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = 0.6f;

        click = Notes("click", 0.05f, 0.35f, 880f);
        correct = Notes("correct", 0.09f, 0.45f, 659f, 988f);
        wrong = Notes("wrong", 0.16f, 0.5f, 196f, 147f);
        victory = Notes("victory", 0.11f, 0.45f, 523f, 659f, 784f, 1047f);
        defeat = Notes("defeat", 0.18f, 0.45f, 392f, 330f, 262f);
        levelUp = Notes("levelup", 0.08f, 0.4f, 523f, 784f, 659f, 1047f, 1319f);
    }

    /// <summary>Una secuencia de notas cortas con onda cuadrada suave.</summary>
    static AudioClip Notes(string name, float noteLength, float volume, params float[] freqs)
    {
        int perNote = Mathf.RoundToInt(noteLength * Rate);
        var data = new float[perNote * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
        {
            float f = freqs[n];
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - (float)i / perNote);
                float wave = Mathf.Sin(2f * Mathf.PI * f * t);
                wave = Mathf.Clamp(wave * 2.5f, -1f, 1f) * 0.6f + wave * 0.4f;
                data[n * perNote + i] = wave * env * volume;
            }
        }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void Play(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip);
    }

    public static void Click() { if (I != null) I.Play(I.click); }
    public static void Correct() { if (I != null) I.Play(I.correct); }
    public static void Wrong() { if (I != null) I.Play(I.wrong); }
    public static void Victory() { if (I != null) I.Play(I.victory); }
    public static void Defeat() { if (I != null) I.Play(I.defeat); }
    public static void LevelUp() { if (I != null) I.Play(I.levelUp); }
}
