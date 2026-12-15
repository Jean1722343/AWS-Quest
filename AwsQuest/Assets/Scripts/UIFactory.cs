using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Utilidades para construir la interfaz por código (sin prefabs).</summary>
public static class UIFactory
{
    public static readonly Color Ink = new Color(0.14f, 0.18f, 0.24f);      // azul oscuro
    public static readonly Color Orange = new Color(1f, 0.6f, 0f);
    public static readonly Color PanelBg = new Color(0f, 0f, 0f, 0.5f);

    static Font font;
    static Sprite circle;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                float r = s / 2f;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
                    }
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            }
            return circle;
        }
    }

    public static Canvas CreateCanvas(string name, int order, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        // En un celular el dedo siempre se mueve unos píxeles al tocar. Con el umbral por defecto (10 px) ese toque
        // contaba como un arrastre de la lista y el botón no hacía nada («a veces no deja comprar»): ahora son unos 2,5 mm.
        int drag = Mathf.Max(12, Mathf.RoundToInt(Screen.dpi > 50f ? Screen.dpi * 0.1f : Mathf.Min(Screen.width, Screen.height) * 0.03f));
        if (EventSystem.current != null) { EventSystem.current.pixelDragThreshold = drag; return; }
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>().pixelDragThreshold = drag;
#if ENABLE_INPUT_SYSTEM
        var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Ocupa una fracción del padre (0..1 en cada eje).</summary>
    public static void SetAnchors(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void Stretch(RectTransform rt, float margin = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margin, margin);
        rt.offsetMax = new Vector2(-margin, -margin);
    }

    /// <summary>Tamaño fijo pegado a un punto del padre (esquina, borde o centro).</summary>
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static Image Box(Transform parent, string name, Color color)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Image Area(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
    {
        var img = Box(parent, name, color);
        SetAnchors(img.rectTransform, x0, y0, x1, y1);
        return img;
    }

    /// <summary>Texto que rellena a su padre (con margen).</summary>
    public static Text Label(Transform parent, string text, int size, TextAnchor align, Color color, float margin = 0f)
    {
        var rt = Rect(parent, "Text");
        Stretch(rt, margin);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Button Btn(Transform parent, string label, int size, Color bg, UnityAction onClick, out Text text)
    {
        var img = Box(parent, "Button", bg);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.selectedColor = new Color(1f, 0.95f, 0.6f);
        colors.highlightedColor = new Color(1f, 0.95f, 0.75f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        btn.colors = colors;
        // Estilo: esquinas redondeadas, brillo superior y sombra
        img.sprite = Icons.Rounded;
        img.type = Image.Type.Sliced;
        var shine = Box(img.transform, "Brillo", new Color(1f, 1f, 1f, 0.14f));
        shine.sprite = Icons.Rounded;
        shine.type = Image.Type.Sliced;
        shine.raycastTarget = false;
        SetAnchors(shine.rectTransform, 0.02f, 0.5f, 0.98f, 0.96f);
        var shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0, -5);
        btn.onClick.AddListener(AudioFx.Click);
        btn.onClick.AddListener(onClick);
        text = Label(img.transform, label, size, TextAnchor.MiddleCenter, Color.white, 14f);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 18;
        text.resizeTextMaxSize = size;
        return btn;
    }

    /// <summary>Barra de progreso. Devuelve el relleno; usa SetBar para actualizarla.</summary>
    public static RectTransform Bar(Transform parent, Color back, Color fill, out RectTransform barRect)
    {
        var bg = Box(parent, "Bar", back);
        barRect = bg.rectTransform;
        var f = Box(bg.transform, "Fill", fill);
        Stretch(f.rectTransform);
        return f.rectTransform;
    }

    public static void SetBar(RectTransform fill, float fraction)
    {
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }
}
