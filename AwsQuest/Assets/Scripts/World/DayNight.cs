using UnityEngine;

/// <summary>
/// Ciclo de día y noche: el sol recorre el cielo (un día completo dura unos minutos), con amanecer y
/// atardecer cálidos y una noche azulada iluminada por la luna. El cielo, la niebla y la luz ambiental cambian con la hora.
/// </summary>
public class DayNight : MonoBehaviour
{
    public static float Hour = 9f;              // 0 a 24
    public static float CinematicHour = 10f;    // hora fija mientras dura una cinemática
    public static float Doom;                   // 0 a 1: cielo de tormenta roja (Lord Downtime)
    const float DayMinutes = 8f;                // minutos reales por día completo

    /// <summary>Hora del día que comparten todos los jugadores: sale del reloj mundial (UTC), igual en todos los dispositivos.</summary>
    public static float SharedHour
    {
        get
        {
            double secs = (System.DateTime.UtcNow - new System.DateTime(2025, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalSeconds;
            double day = DayMinutes * 60.0;
            return (float)(secs % day / day * 24.0);
        }
    }

    Light sun;
    Material sky;
    Color top0, hor0, cloud0, ambSky0, ambEq0, ambGround0, fog0, sunColor0;
    float sunIntensity0;
    bool ready, wasNight;

    void Start()
    {
        sun = GetComponent<Light>();
        sky = RenderSettings.skybox;
        Capture();
    }

    void Capture()
    {
        if (sky == null || sun == null) return;
        top0 = sky.GetColor("_Top");
        hor0 = sky.GetColor("_Horizon");
        cloud0 = sky.HasProperty("_CloudShade") ? sky.GetColor("_CloudShade") : Color.white;
        ambSky0 = RenderSettings.ambientSkyColor;
        ambEq0 = RenderSettings.ambientEquatorColor;
        ambGround0 = RenderSettings.ambientGroundColor;
        fog0 = RenderSettings.fogColor;
        sunColor0 = sun.color;
        sunIntensity0 = sun.intensity;
        ready = true;
    }

    void Update()
    {
        if (!ready) { Capture(); return; }
        var g = Game.I;
        if (g != null && !g.CinematicActive && !g.Paused) Hour = Mathf.Repeat(Hour + Time.deltaTime * 24f / (DayMinutes * 60f), 24f);
        // Con más jugadores en la sala, la hora es la misma para todos: sale del reloj mundial, no del de cada partida
        if (g != null && !g.CinematicActive && Net.I != null && Net.I.InCompany)
        {
            float shared = SharedHour;
            float diff = Mathf.DeltaAngle(Hour * 15f, shared * 15f) / 15f;
            Hour = Mathf.Abs(diff) < 0.02f ? shared : Mathf.Repeat(Hour + Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), Time.unscaledDeltaTime * 2.5f), 24f);
        }
        if (g != null && g.CinematicActive) Hour = CinematicHour;
        else if (g != null && g.player != null)
        {
            // Cerca de la Fortaleza Downtime el cielo se vuelve rojo y oscuro
            Vector3 pp = g.player.transform.position;
            float dist = Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(0f, 155f));
            bool lordDown = g.save != null && (g.save.bosses & (1 << Story.BossIndex("lord"))) != 0;
            Doom = Mathf.MoveTowards(Doom, lordDown ? 0f : Mathf.Clamp01((95f - dist) / 45f) * 0.85f, Time.deltaTime * 0.4f);
        }

        // day: 1 a mediodía, 0 de noche (con transición suave al amanecer y al atardecer)
        float sunHeight = Mathf.Sin((Hour - 6f) / 12f * Mathf.PI);
        float day = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sunHeight * 2.2f + 0.35f));
        float dusk = Mathf.Clamp01(1f - Mathf.Abs(sunHeight) * 3.5f) * (Hour > 4f && Hour < 20f ? 1f : 0.4f);

        // Sol de día; de noche, la luna (misma luz, más tenue y azul)
        bool night = sunHeight < -0.05f;
        float elev = night ? 50f : Mathf.Lerp(8f, 75f, Mathf.Clamp01(sunHeight));
        float azim = night ? 140f : Mathf.Lerp(-80f, 80f, Mathf.Clamp01((Hour - 6f) / 12f));
        transform.rotation = Quaternion.Euler(elev, azim, 0f);
        Color warm = new Color(1f, 0.62f, 0.38f), moon = new Color(0.55f, 0.66f, 1f);
        sun.color = night ? moon : Color.Lerp(sunColor0, warm, dusk);
        sun.intensity = night ? 0.4f : Mathf.Lerp(0.55f, sunIntensity0, day);
        sun.shadowStrength = night ? 0.3f : 0.6f;

        Color nightTop = new Color(0.03f, 0.05f, 0.16f), nightHor = new Color(0.12f, 0.16f, 0.32f), duskHor = new Color(1f, 0.55f, 0.35f);
        sky.SetColor("_Top", Color.Lerp(nightTop, top0, day));
        sky.SetColor("_Horizon", Color.Lerp(Color.Lerp(nightHor, hor0, day), duskHor, dusk * 0.7f));
        if (sky.HasProperty("_CloudShade")) sky.SetColor("_CloudShade", Color.Lerp(new Color(0.25f, 0.28f, 0.42f), Color.Lerp(cloud0, new Color(1f, 0.7f, 0.6f), dusk * 0.6f), day));
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.18f, 0.24f, 0.45f), ambSky0, day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.16f, 0.18f, 0.3f), Color.Lerp(ambEq0, warm, dusk * 0.25f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.1f, 0.1f, 0.16f), ambGround0, day);
        RenderSettings.fogColor = Color.Lerp(new Color(0.12f, 0.16f, 0.3f), Color.Lerp(fog0, duskHor, dusk * 0.35f), day);

        if (Doom > 0.001f)
        {
            float k = Doom;
            sky.SetColor("_Top", Color.Lerp(sky.GetColor("_Top"), new Color(0.1f, 0.01f, 0.03f), k));
            sky.SetColor("_Horizon", Color.Lerp(sky.GetColor("_Horizon"), new Color(0.62f, 0.1f, 0.06f), k));
            if (sky.HasProperty("_CloudShade")) sky.SetColor("_CloudShade", Color.Lerp(sky.GetColor("_CloudShade"), new Color(0.35f, 0.08f, 0.1f), k));
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.42f, 0.16f, 0.18f), k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.34f, 0.13f, 0.14f), k);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(0.16f, 0.06f, 0.07f), k);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.3f, 0.06f, 0.06f), k);
            sun.color = Color.Lerp(sun.color, new Color(1f, 0.42f, 0.34f), k);
            sun.intensity *= 1f - 0.35f * k;
        }

        if (g != null && night != wasNight)
        {
            wasNight = night;
            g.Toast(night ? "Anochece en Nubaria" : "Amanece en Nubaria");
        }
    }
}
