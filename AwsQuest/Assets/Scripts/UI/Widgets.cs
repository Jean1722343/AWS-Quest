using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Joystick táctil (también funciona con el ratón).</summary>
public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform knob;
    public Vector2 Value { get; private set; }
    public bool Held { get; private set; }

    public void OnPointerDown(PointerEventData e) { if (ControlLayout.Editing) return; Held = true; OnDrag(e); }

    public void OnDrag(PointerEventData e)
    {
        if (ControlLayout.Editing) return;
        var rt = (RectTransform)transform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return;
        float radius = rt.rect.width * 0.5f;
        Value = Vector2.ClampMagnitude((local - rt.rect.center) / radius, 1f);
        knob.anchoredPosition = Value * radius * 0.6f;
    }

    public void OnPointerUp(PointerEventData e) { Release(); }
    void OnDisable() { Release(); }

    void Release()
    {
        Held = false;
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
}

/// <summary>Zona de la pantalla para girar la cámara arrastrando el dedo.</summary>
public class CameraDrag : MonoBehaviour, IDragHandler
{
    public void OnDrag(PointerEventData e)
    {
        if (Game.I == null || Game.I.cam == null) return;
        float scale = 1080f / Mathf.Max(1, Screen.height);
        Game.I.cam.dragInput += new Vector2(e.delta.x * 0.18f * scale, e.delta.y * 0.12f * scale);
    }
}

/// <summary>Botón que actúa al pulsar (no al soltar): más ágil para combatir.</summary>
public class PressButton : MonoBehaviour, IPointerDownHandler
{
    public System.Action onPress;
    public void OnPointerDown(PointerEventData e)
    {
        if (ControlLayout.Editing) return;
        if (onPress != null) onPress();
        transform.localScale = Vector3.one * 0.9f;
    }
    void Update() { transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, Time.unscaledDeltaTime * 12f); }
}

/// <summary>Elemento que aparece y desaparece suavemente.</summary>
public class Fader : MonoBehaviour
{
    public float life = 3f, fadeIn = 0.3f, fadeOut = 0.6f;
    public bool destroy = true;
    CanvasGroup group;
    float t;

    void Awake()
    {
        group = gameObject.GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
    }

    public void Restart() { t = 0f; gameObject.SetActive(true); }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float a = t < fadeIn ? t / fadeIn : t > life - fadeOut ? (life - t) / fadeOut : 1f;
        group.alpha = Mathf.Clamp01(a);
        float s = t < fadeIn ? Mathf.Lerp(1.15f, 1f, t / fadeIn) : 1f;
        transform.localScale = Vector3.one * s;
        if (t >= life)
        {
            if (destroy) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
    }
}

/// <summary>Dibuja diagramas de arquitectura: cajas de servicios unidas con flechas.</summary>
public static class DiagramUI
{
    public static void Draw(RectTransform area, DiagramDef def, float width, float height)
    {
        // Flechas primero (debajo de las cajas)
        for (int e = 0; e + 1 < def.edges.Length; e += 2)
        {
            Vector2 a = Scale(def.positions[def.edges[e]], width, height);
            Vector2 b = Scale(def.positions[def.edges[e + 1]], width, height);
            Vector2 dir = (b - a).normalized;
            Vector2 start = a + dir * 95f, end = b - dir * 105f;
            float len = Vector2.Distance(start, end);
            if (len < 5f) continue;
            var line = UIFactory.Box(area, "Arrow", new Color(1f, 1f, 1f, 0.85f));
            var rt = line.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = start;
            rt.sizeDelta = new Vector2(len, 6f);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var head = UIFactory.Box(area, "Head", new Color(1f, 1f, 1f, 0.95f));
            var hr = head.rectTransform;
            hr.anchorMin = hr.anchorMax = Vector2.zero;
            hr.anchoredPosition = end;
            hr.sizeDelta = new Vector2(22f, 22f);
            hr.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 45f);
            int labelIndex = e / 2;
            if (def.edgeLabels != null && labelIndex < def.edgeLabels.Length && def.edgeLabels[labelIndex].Length > 0)
            {
                var lbl = UIFactory.Rect(area, "Label");
                lbl.anchorMin = lbl.anchorMax = Vector2.zero;
                lbl.anchoredPosition = (start + end) / 2f + new Vector2(0, 26f);
                lbl.sizeDelta = new Vector2(240f, 40f);
                var t = UIFactory.Label(lbl, def.edgeLabels[labelIndex], 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.5f));
                t.fontStyle = FontStyle.Italic;
            }
        }
        for (int i = 0; i < def.nodes.Length; i++)
        {
            Vector2 p = Scale(def.positions[i], width, height);
            var box = UIFactory.Box(area, "Node", new Color(0.12f, 0.15f, 0.22f, 0.98f));
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.anchoredPosition = p;
            rt.sizeDelta = new Vector2(190f, 96f);
            var stripe = UIFactory.Box(box.transform, "Stripe", def.colors[i]);
            UIFactory.SetAnchors(stripe.rectTransform, 0f, 0.82f, 1f, 1f);
            var border = box.gameObject.AddComponent<Outline>();
            border.effectColor = def.colors[i];
            border.effectDistance = new Vector2(3, -3);
            var t = UIFactory.Label(box.transform, def.nodes[i], 26, TextAnchor.MiddleCenter, Color.white, 8f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = 26;
            t.fontStyle = FontStyle.Bold;
        }
    }

    static Vector2 Scale(Vector2 p, float w, float h)
    {
        return new Vector2(Mathf.Lerp(110f, w - 110f, p.x), Mathf.Lerp(60f, h - 60f, p.y));
    }
}

/// <summary>
/// Controles táctiles personalizables (como en los RPG de móvil): posición, tamaño y opacidad,
/// guardados en el dispositivo.
/// </summary>
public class ControlLayout : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public static bool Editing;
    static ControlLayout selected;
    static readonly System.Collections.Generic.List<ControlLayout> all = new System.Collections.Generic.List<ControlLayout>();

    string id;
    Vector2 defaultPos;
    float scale = 1f;
    RectTransform rt;
    Outline mark;

    public static void Register(RectTransform rt, string id)
    {
        var c = rt.gameObject.AddComponent<ControlLayout>();
        c.id = id;
        c.rt = rt;
        c.defaultPos = rt.anchoredPosition;
        var saved = PlayerPrefs.GetString("ctl_" + id, "");
        var parts = saved.Split(';');
        float x, y, s;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (parts.Length == 3 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, inv, out x)
            && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out y)
            && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out s))
        {
            rt.anchoredPosition = new Vector2(x, y);
            c.scale = Mathf.Clamp(s, 0.6f, 1.6f);
            rt.localScale = Vector3.one * c.scale;
        }
        all.Add(c);
    }

    void OnDestroy() { all.Remove(this); if (selected == this) selected = null; }

    public void OnPointerDown(PointerEventData e)
    {
        if (!Editing) return;
        if (selected != null && selected.mark != null) selected.mark.enabled = false;
        selected = this;
        if (mark == null)
        {
            mark = gameObject.AddComponent<Outline>();
            mark.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
            mark.effectDistance = new Vector2(5, -5);
        }
        mark.enabled = true;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!Editing) return;
        var canvas = GetComponentInParent<Canvas>();
        float f = canvas != null ? canvas.scaleFactor : 1f;
        rt.anchoredPosition += e.delta / f;
    }

    public static void ScaleSelected(float d)
    {
        if (selected == null) return;
        selected.scale = Mathf.Clamp(selected.scale + d, 0.6f, 1.6f);
        selected.rt.localScale = Vector3.one * selected.scale;
    }

    public static void ApplyOpacity(CanvasGroup g) { g.alpha = PlayerPrefs.GetFloat("ctl_opacity", 0.9f); }

    public static void ChangeOpacity(float d, CanvasGroup g)
    {
        PlayerPrefs.SetFloat("ctl_opacity", Mathf.Clamp(PlayerPrefs.GetFloat("ctl_opacity", 0.9f) + d, 0.3f, 1f));
        ApplyOpacity(g);
    }

    public static void ResetAll()
    {
        foreach (var c in all)
        {
            c.rt.anchoredPosition = c.defaultPos;
            c.scale = 1f;
            c.rt.localScale = Vector3.one;
        }
    }

    public static void SaveAll()
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var c in all)
        {
            if (c.mark != null) c.mark.enabled = false;
            PlayerPrefs.SetString("ctl_" + c.id, c.rt.anchoredPosition.x.ToString(inv) + ";" + c.rt.anchoredPosition.y.ToString(inv) + ";" + c.scale.ToString(inv));
        }
        PlayerPrefs.Save();
    }
}
