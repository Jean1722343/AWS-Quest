using UnityEngine;

/// <summary>
/// Ciclo de día y noche: el sol recorre el cielo (un día completo dura unos minutos), con amanecer y
/// atardecer cálidos y una noche azulada iluminada por la luna. El cielo, la niebla y la luz ambiental cambian con la hora.
/// </summary>
public class DayNight : MonoBehaviour
{
    public static float Hour = 9f;              // 0 a 24
    const float DayMinutes = 8f;                // minutos reales por día completo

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
        if (g != null && g.CinematicActive) Hour = 10f;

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

        if (g != null && night != wasNight)
        {
            wasNight = night;
            g.Toast(night ? "Anochece en Nubaria: los faroles se encienden" : "Amanece en Nubaria");
        }
    }
}
