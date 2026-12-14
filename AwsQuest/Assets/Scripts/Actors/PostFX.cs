using UnityEngine;

/// <summary>Posprocesado de la cámara: bloom suave, colores más vivos y viñeta (calidad "Alta").</summary>
[RequireComponent(typeof(Camera))]
public class PostFX : MonoBehaviour
{
    public static bool Enabled = true;
    public float threshold = 0.92f, intensity = 0.2f, saturation = 1.06f, contrast = 1.04f, vignette = 0.6f;
    public Color tint = new Color(0.98f, 0.99f, 1.01f);
    Material mat;

    void Awake()
    {
        var shader = Shader.Find("Hidden/AWSQuest/PostFX");
        if (shader != null && shader.isSupported) mat = new Material(shader);
        Enabled = PlayerPrefs.GetInt("postfx", SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500 ? 0 : 1) == 1;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null || !Enabled)
        {
            Graphics.Blit(src, dst);
            return;
        }
        mat.SetFloat("_Threshold", threshold);
        mat.SetFloat("_Intensity", intensity);
        mat.SetFloat("_Saturation", saturation);
        mat.SetFloat("_Contrast", contrast);
        mat.SetFloat("_Vignette", vignette);
        mat.SetColor("_Tint", tint);
        int w = Mathf.Max(64, src.width / 4), h = Mathf.Max(64, src.height / 4);
        var a = RenderTexture.GetTemporary(w, h, 0, src.format);
        var b = RenderTexture.GetTemporary(w, h, 0, src.format);
        Graphics.Blit(src, a, mat, 0);
        mat.SetVector("_Dir", new Vector4(1, 0, 0, 0));
        Graphics.Blit(a, b, mat, 1);
        mat.SetVector("_Dir", new Vector4(0, 1, 0, 0));
        Graphics.Blit(b, a, mat, 1);
        mat.SetVector("_Dir", new Vector4(2, 0, 0, 0));
        Graphics.Blit(a, b, mat, 1);
        mat.SetVector("_Dir", new Vector4(0, 2, 0, 0));
        Graphics.Blit(b, a, mat, 1);
        mat.SetTexture("_Bloom", a);
        Graphics.Blit(src, dst, mat, 2);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
    }
}
