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

/// <summary>Zona de la pantalla para girar la cámara arrastrando un dedo y acercarla o alejarla pellizcando con dos.</summary>
public class CameraDrag : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    readonly System.Collections.Generic.Dictionary<int, Vector2> fingers = new System.Collections.Generic.Dictionary<int, Vector2>();

    readonly System.Collections.Generic.Dictionary<int, Vector2> origin = new System.Collections.Generic.Dictionary<int, Vector2>();
    readonly System.Collections.Generic.HashSet<int> moving = new System.Collections.Generic.HashSet<int>();

    public void OnPointerDown(PointerEventData e)
    {
        fingers[e.pointerId] = e.position; origin[e.pointerId] = e.position; moving.Remove(e.pointerId);
        // Con ratón, un clic izquierdo sobre el juego es un ataque
        if (Game.Desktop && e.button == PointerEventData.InputButton.Left && Game.I != null && Game.I.player != null && !Game.I.Paused) Game.I.player.Attack();
    }
    public void OnPointerUp(PointerEventData e) { fingers.Remove(e.pointerId); origin.Remove(e.pointerId); moving.Remove(e.pointerId); }
    void OnDisable() { fingers.Clear(); origin.Clear(); moving.Clear(); }

    /// <summary>
    /// Un toque que apenas se mueve no es un giro de cámara: es un botón que no se acertó del todo o un dedo
    /// apoyado. Hasta que el dedo no recorre unos 3 mm, la cámara no se entera.
    /// </summary>
    bool Deliberate(PointerEventData e)
    {
        if (moving.Contains(e.pointerId)) return true;
        Vector2 from;
        if (!origin.TryGetValue(e.pointerId, out from)) from = e.pressPosition;
        float dpi = Screen.dpi > 50f ? Screen.dpi : 160f;
        if ((e.position - from).magnitude < Mathf.Max(14f, dpi * 0.11f)) return false;
        moving.Add(e.pointerId);
        return true;
    }

    public void OnDrag(PointerEventData e)
    {
        if (Game.I == null || Game.I.cam == null) return;
        if (e.button != PointerEventData.InputButton.Left) return;   // el botón derecho del ratón ya gira la cámara por su cuenta
        float scale = 1080f / Mathf.Max(1, Screen.height);
        if (!Deliberate(e)) { fingers[e.pointerId] = e.position; return; }
        if (fingers.Count >= 2 && fingers.ContainsKey(e.pointerId))
        {
            // Pellizco: cuánto cambia la separación entre los dos dedos
            Vector2 other = e.position;
            foreach (var kv in fingers) if (kv.Key != e.pointerId) { other = kv.Value; break; }
            float before = Vector2.Distance(fingers[e.pointerId], other), after = Vector2.Distance(e.position, other);
            fingers[e.pointerId] = e.position;
            Game.I.cam.Zoom((after - before) * 0.018f * scale);
            return;
        }
        fingers[e.pointerId] = e.position;
        Game.I.cam.dragInput += new Vector2(e.delta.x * 0.11f * scale, e.delta.y * 0.07f * scale);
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
    // Colores de las categorías de los iconos oficiales de arquitectura de AWS
    static readonly Color Storage = new Color(0.48f, 0.63f, 0.09f), Compute = new Color(0.93f, 0.44f, 0f);
    static readonly Color Database = new Color(0.79f, 0.15f, 0.82f), Network = new Color(0.55f, 0.31f, 1f);
    static readonly Color Security = new Color(0.87f, 0.2f, 0.3f), Integration = new Color(0.91f, 0.08f, 0.48f);
    static readonly Color Ink = new Color(0.14f, 0.18f, 0.24f), Line = new Color(0.33f, 0.38f, 0.45f);

    /// <summary>Icono y color de categoría para un nodo según su nombre (como en los diagramas de AWS).</summary>
    static void Classify(string n, out string icon, out Color color, out bool external)
    {
        string s = n.ToLowerInvariant();
        external = false;
        if (s.Contains("usuario") || s.Contains("jugador") || s == "app" || s.Contains("celular") || s.Contains("navegador")) { icon = "user"; color = new Color(0.45f, 0.5f, 0.58f); external = true; return; }
        if (s.Contains("api gateway")) { icon = "api"; color = Integration; return; }
        if (s.Contains("load balancer") || s.Contains("balanceador")) { icon = "lb"; color = Network; return; }
        if (s.Contains("cloudwatch") || s.Contains("logs")) { icon = "logs"; color = Integration; return; }
        if (s.Contains("waf") || s.Contains("grupo de seguridad")) { icon = "shield"; color = Security; return; }
        if (s.Contains("stream")) { icon = "stream"; color = Database; return; }
        if (s.Contains("ebs") || s.Contains("volumen")) { icon = "disk"; color = Storage; return; }
        if (s.Contains("cloudfront") || s.Contains("borde")) { icon = "cloudfront"; color = Network; return; }
        if (s.Contains("iam") || s.Contains("rol") || s.Contains("política") || s.Contains("credenciales") || s.Contains("allow")) { icon = "iam"; color = Security; return; }
        if (s.Contains("lambda")) { icon = "lambda"; color = Compute; return; }
        if (s.Contains("ec2") || s.Contains("instancia") || s.Contains("ami")) { icon = "ec2"; color = Compute; return; }
        if (s.Contains("dynamo") || s.Contains("tabla") || s.Contains("partición") || s.Contains("índice")) { icon = "dynamo"; color = Database; return; }
        if (s.Contains("s3") || s.Contains("bucket") || s.Contains("versiones") || s.Contains("glacier") || s.Contains("recurso")) { icon = "s3"; color = Storage; return; }
        icon = "cloud"; color = new Color(0.25f, 0.3f, 0.4f);
    }

    static Image Rect(RectTransform parent, string name, Color c, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var img = UIFactory.Box(parent, name, c);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        if (sprite != null) { img.sprite = sprite; img.type = sprite == Icons.Rounded || sprite == Icons.RoundedSmall ? Image.Type.Sliced : Image.Type.Simple; }
        img.raycastTarget = false;
        return img;
    }

    static void Dashed(RectTransform parent, Vector2 min, Vector2 max, Color c, float w)
    {
        const float dash = 16f, gap = 10f;
        for (float x = min.x; x < max.x; x += dash + gap)
        {
            float l = Mathf.Min(dash, max.x - x);
            Rect(parent, "Guion", c, new Vector2(x + l / 2f, min.y), new Vector2(l, w));
            Rect(parent, "Guion", c, new Vector2(x + l / 2f, max.y), new Vector2(l, w));
        }
        for (float y = min.y; y < max.y; y += dash + gap)
        {
            float l = Mathf.Min(dash, max.y - y);
            Rect(parent, "Guion", c, new Vector2(min.x, y + l / 2f), new Vector2(w, l));
            Rect(parent, "Guion", c, new Vector2(max.x, y + l / 2f), new Vector2(w, l));
        }
    }

    static void Frame(RectTransform parent, Vector2 min, Vector2 max, Color c, float w)
    {
        Rect(parent, "Borde", c, new Vector2((min.x + max.x) / 2f, min.y), new Vector2(max.x - min.x, w));
        Rect(parent, "Borde", c, new Vector2((min.x + max.x) / 2f, max.y), new Vector2(max.x - min.x, w));
        Rect(parent, "Borde", c, new Vector2(min.x, (min.y + max.y) / 2f), new Vector2(w, max.y - min.y));
        Rect(parent, "Borde", c, new Vector2(max.x, (min.y + max.y) / 2f), new Vector2(w, max.y - min.y));
    }

    static Text Label(RectTransform parent, string text, int size, Color c, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var r = UIFactory.Rect(parent, "Texto");
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        var t = UIFactory.Label(r, text, size, anchor, c);
        t.fontStyle = style;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = size;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Diagrama de arquitectura al estilo de los de AWS: grupos, iconos por categoría, flechas numeradas y datos en movimiento.</summary>
    public static void Draw(RectTransform area, DiagramDef def, float width, float height)
    {
        var bg = area.GetComponent<Image>();
        if (bg != null) { bg.color = new Color(0.97f, 0.975f, 0.985f, 1f); bg.sprite = Icons.Rounded; bg.type = Image.Type.Sliced; }
        int n = def.nodes.Length;
        var pos = new Vector2[n];
        var icons = new string[n];
        var cols = new Color[n];
        var ext = new bool[n];
        for (int i = 0; i < n; i++)
        {
            pos[i] = Scale(def.positions[i], width, height);
            Classify(def.nodes[i], out icons[i], out cols[i], out ext[i]);
        }

        // Grupos: AWS Cloud (todo lo que no es externo) y, dentro, la región
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            if (ext[i]) continue;
            any = true;
            min = Vector2.Min(min, pos[i]);
            max = Vector2.Max(max, pos[i]);
        }
        if (any)
        {
            Vector2 cMin = min - new Vector2(125f, 118f), cMax = max + new Vector2(125f, 160f);
            cMin = Vector2.Max(cMin, new Vector2(8f, 8f));
            cMax = Vector2.Min(cMax, new Vector2(width - 8f, height - 8f));
            Rect(area, "Nube", new Color(1f, 1f, 1f, 1f), (cMin + cMax) / 2f, cMax - cMin);
            Frame(area, cMin, cMax, Ink, 3f);
            var tag = Rect(area, "Etiqueta AWS", Ink, new Vector2(cMin.x + 26f, cMax.y - 22f), new Vector2(46f, 40f));
            var cloudIcon = Rect(area, "Icono nube", Color.white, new Vector2(cMin.x + 26f, cMax.y - 22f), new Vector2(34f, 34f), Icons.Get("cloud"));
            Label(area, "AWS Cloud", 22, Ink, new Vector2(cMin.x + 120f, cMax.y - 22f), new Vector2(140f, 34f), FontStyle.Bold, TextAnchor.MiddleLeft);
            Vector2 rMin = cMin + new Vector2(22f, 18f), rMax = cMax - new Vector2(22f, 52f);
            Dashed(area, rMin, rMax, new Color(0f, 0.6f, 0.65f), 3f);
            // La etiqueta de la región va arriba a la derecha, lejos de la de AWS Cloud y de los iconos
            Label(area, "Región us-east-1", 19, new Color(0f, 0.5f, 0.55f), new Vector2(rMax.x - 105f, rMax.y - 18f), new Vector2(190f, 28f), FontStyle.Bold, TextAnchor.MiddleRight);
        }

        // Flechas con su punta, etiqueta en píldora y número de paso
        var flow = area.gameObject.AddComponent<DiagramFlow>();
        var parts = area.gameObject.AddComponent<DiagramParts>();
        var canvasArea = area;
        int step = 0;
        for (int e = 0; e + 1 < def.edges.Length; e += 2)
        {
            Vector2 a = pos[def.edges[e]], b = pos[def.edges[e + 1]];
            Vector2 dir = (b - a).normalized;
            Vector2 start = a + new Vector2(0, 12f) + dir * 58f, end = b + new Vector2(0, 12f) - dir * 62f;   // de centro de icono a centro de icono
            float len = Vector2.Distance(start, end);
            if (len < 5f) continue;
            // Cada flecha va en su propio grupo, para poder mostrarla u ocultarla en las lecciones
            area = UIFactory.Rect(canvasArea, "Arista");
            UIFactory.Stretch(area);
            parts.edges.Add(area.gameObject);
            parts.from.Add(def.edges[e]);
            parts.to.Add(def.edges[e + 1]);
            var line = Rect(area, "Flecha", Line, (start + end) / 2f, new Vector2(len, 4f));
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var head = Rect(area, "Punta", Line, end, new Vector2(26f, 26f), Icons.Get("arrow"));
            head.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            flow.Add(start, end, cols[def.edges[e + 1]]);
            step++;
            Vector2 mid = (start + end) / 2f;
            Vector2 normal = new Vector2(-dir.y, dir.x);
            if (normal.y < 0) normal = -normal;
            int li = e / 2;
            string label = def.edgeLabels != null && li < def.edgeLabels.Length ? def.edgeLabels[li] : "";
            var badge = Rect(area, "Paso", new Color(0.93f, 0.44f, 0f), mid + normal * 2f - dir * 0f, new Vector2(34f, 34f), Icons.Get("orb"));
            Label(area, step.ToString(), 20, Color.white, badge.rectTransform.anchoredPosition, new Vector2(34f, 34f), FontStyle.Bold);
            if (label.Length > 0)
            {
                Vector2 lp = mid + normal * 36f;
                var pill = Rect(area, "Pildora", Color.white, lp, new Vector2(Mathf.Max(80f, label.Length * 13f + 26f), 34f), Icons.RoundedSmall);
                pill.gameObject.AddComponent<Outline>().effectColor = new Color(0.33f, 0.38f, 0.45f, 0.5f);
                Label(area, label, 20, Ink, lp, new Vector2(Mathf.Max(80f, label.Length * 13f + 20f), 30f), FontStyle.Italic);
            }
        }

        // Nodos: icono blanco sobre un cuadro del color de su categoría y el nombre debajo
        for (int i = 0; i < n; i++)
        {
            Vector2 p = pos[i];
            area = UIFactory.Rect(canvasArea, "Nodo");
            UIFactory.Stretch(area);
            parts.nodes.Add(area.gameObject.AddComponent<CanvasGroup>());
            // Zona táctil del nodo (para las preguntas de las lecciones)
            var touch = Rect(area, "Toque", new Color(1, 1, 1, 0f), p + new Vector2(0, -8f), new Vector2(210f, 170f));
            touch.raycastTarget = true;
            int nodeIndex = i;
            touch.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (parts.onNode != null) parts.onNode(nodeIndex); });
            parts.positions.Add(p);
            if (ext[i])
            {
                Rect(area, "Actor", cols[i], p + new Vector2(0, 12f), new Vector2(70f, 70f), Icons.Get("user"));
            }
            else
            {
                var shadow = Rect(area, "Sombra", new Color(0, 0, 0, 0.12f), p + new Vector2(4f, 8f), new Vector2(80f, 80f), Icons.RoundedSmall);
                var tile = Rect(area, "Servicio", cols[i], p + new Vector2(0, 12f), new Vector2(80f, 80f), Icons.RoundedSmall);
                Rect(tile.rectTransform, "Brillo", new Color(1f, 1f, 1f, 0.16f), new Vector2(40f, 61f), new Vector2(74f, 34f), Icons.RoundedSmall);
                Rect(tile.rectTransform, "Icono", Color.white, new Vector2(40f, 40f), new Vector2(56f, 56f), Icons.Get(icons[i]));
                tile.gameObject.AddComponent<DiagramPop>().delay = 0.08f * i;
            }
            // Nombre en una sola línea bajo el icono (la letra se reduce si hace falta)
            Label(area, def.nodes[i].Replace("\n", " "), 21, Ink, p + new Vector2(0, -50f), new Vector2(236f, 30f), FontStyle.Bold);
        }
    }

    static Vector2 Scale(Vector2 p, float w, float h)
    {
        return new Vector2(Mathf.Lerp(170f, w - 170f, p.x), Mathf.Lerp(120f, h - 170f, p.y));
    }
}

/// <summary>Gráfico de radar (diagrama de habilidades) construido con piezas de imagen.</summary>
public static class Radar
{
    static void Seg(RectTransform parent, Vector2 a, Vector2 b, float w, Color c)
    {
        var img = UIFactory.Box(parent, "Linea", c);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = a;
        rt.sizeDelta = new Vector2(Vector2.Distance(a, b) + w * 0.5f, w);
        rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
    }

    static Vector2 P(int i, int n, float r)
    {
        float ang = Mathf.PI / 2f - i * Mathf.PI * 2f / n;
        return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
    }

    public static void Build(RectTransform holder, float[] values, float radius, Color fill, Color line)
    {
        int n = values.Length;
        Color grid = new Color(1f, 1f, 1f, 0.16f);
        for (int ring = 1; ring <= 5; ring++)
            for (int i = 0; i < n; i++) Seg(holder, P(i, n, radius * ring / 5f), P((i + 1) % n, n, radius * ring / 5f), ring == 5 ? 3f : 1.5f, grid);
        for (int i = 0; i < n; i++) Seg(holder, Vector2.zero, P(i, n, radius), 1.5f, grid);
        // Relleno: abanico de líneas desde el centro hasta el contorno de la clase
        for (int i = 0; i < n; i++)
        {
            Vector2 a = P(i, n, radius * values[i]), b = P((i + 1) % n, n, radius * values[(i + 1) % n]);
            int steps = 18;
            float w = Vector2.Distance(a, b) / steps + 3f;
            for (int k = 0; k <= steps; k++) Seg(holder, Vector2.zero, Vector2.Lerp(a, b, k / (float)steps), w, fill);
        }
        for (int i = 0; i < n; i++)
        {
            Vector2 a = P(i, n, radius * values[i]), b = P((i + 1) % n, n, radius * values[(i + 1) % n]);
            Seg(holder, a, b, 5f, line);
            var dot = UIFactory.Box(holder, "Vertice", line);
            dot.sprite = Icons.Get("orb");
            dot.raycastTarget = false;
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dot.rectTransform.anchoredPosition = a;
            dot.rectTransform.sizeDelta = new Vector2(16f, 16f);
        }
    }
}

/// <summary>Piezas de un diagrama (flechas y nodos) para revelarlas paso a paso y responder tocando.</summary>
public class DiagramParts : MonoBehaviour
{
    public readonly System.Collections.Generic.List<GameObject> edges = new System.Collections.Generic.List<GameObject>();
    public readonly System.Collections.Generic.List<CanvasGroup> nodes = new System.Collections.Generic.List<CanvasGroup>();
    public readonly System.Collections.Generic.List<int> from = new System.Collections.Generic.List<int>(), to = new System.Collections.Generic.List<int>();
    public readonly System.Collections.Generic.List<Vector2> positions = new System.Collections.Generic.List<Vector2>();
    public System.Action<int> onNode;

    /// <summary>Muestra las flechas hasta la indicada (−1: ninguna) y atenúa los elementos que aún no participan.</summary>
    public void Reveal(int upTo)
    {
        var lit = new System.Collections.Generic.HashSet<int>();
        for (int e = 0; e < edges.Count; e++)
        {
            edges[e].SetActive(e <= upTo);
            if (e <= upTo) { lit.Add(from[e]); lit.Add(to[e]); }
        }
        for (int i = 0; i < nodes.Count; i++) nodes[i].alpha = upTo < 0 || lit.Contains(i) ? 1f : 0.28f;
    }
}

/// <summary>Latido suave: indica que un elemento se puede tocar.</summary>
public class TapPulse : MonoBehaviour
{
    public float amount = 0.05f, speed = 5f;
    float phase;
    void Awake() { phase = Random.value * 6f; }
    void Update() { transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * speed + phase) * amount); }
    void OnDisable() { transform.localScale = Vector3.one; }
}

/// <summary>Paquetes de datos que recorren las flechas del diagrama, paso a paso.</summary>
public class DiagramFlow : MonoBehaviour
{
    readonly System.Collections.Generic.List<Vector2> a = new System.Collections.Generic.List<Vector2>(), b = new System.Collections.Generic.List<Vector2>();
    readonly System.Collections.Generic.List<RectTransform> dots = new System.Collections.Generic.List<RectTransform>();
    float t;
    /// <summary>−1: los datos recorren todas las flechas por turnos; 0 o más: solo esa flecha, en bucle; −2: ninguno.</summary>
    public int Focus = -1;

    public void Add(Vector2 from, Vector2 to, Color c)
    {
        a.Add(from);
        b.Add(to);
        var img = UIFactory.Box(transform, "Dato", c);
        img.sprite = Icons.Get("orb");
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = new Vector2(18f, 18f);
        img.gameObject.AddComponent<Outline>().effectColor = Color.white;
        dots.Add(rt);
    }

    void Update()
    {
        if (dots.Count == 0) return;
        t += Time.unscaledDeltaTime * 0.9f;
        if (Focus != -1)
        {
            float u1 = (t * 1.2f) % 1.25f;
            for (int i = 0; i < dots.Count; i++)
            {
                bool on1 = i == Focus && u1 <= 1f;
                dots[i].gameObject.SetActive(on1);
                if (on1)
                {
                    dots[i].anchoredPosition = Vector2.Lerp(a[i], b[i], u1 * u1 * (3f - 2f * u1));
                    dots[i].sizeDelta = Vector2.one * 26f;
                    dots[i].SetAsLastSibling();
                }
            }
            return;
        }
        float cycle = dots.Count + 0.6f;
        float k = t % cycle;
        for (int i = 0; i < dots.Count; i++)
        {
            float u = k - i;
            bool on = u >= 0f && u <= 1f;
            dots[i].gameObject.SetActive(on);
            if (on)
            {
                dots[i].anchoredPosition = Vector2.Lerp(a[i], b[i], u * u * (3f - 2f * u));
                dots[i].SetAsLastSibling();
            }
        }
    }
}

/// <summary>Pequeña animación de aparición de los iconos del diagrama.</summary>
public class DiagramPop : MonoBehaviour
{
    public float delay;
    float t;
    void Start() { transform.localScale = Vector3.zero; }
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float u = Mathf.Clamp01((t - delay) / 0.35f);
        float s = u < 1f ? Mathf.Sin(u * Mathf.PI * 0.5f) * (1f + 0.15f * Mathf.Sin(u * Mathf.PI)) : 1f;
        transform.localScale = Vector3.one * s;
        if (u >= 1f) enabled = false;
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

    public static RectTransform Find(string id)
    {
        foreach (var c in all) if (c != null && c.id == id) return c.rt;
        return null;
    }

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
        var saved = PlayerPrefs.GetString("ctl3_" + id, "");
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
            PlayerPrefs.SetString("ctl3_" + c.id, c.rt.anchoredPosition.x.ToString(inv) + ";" + c.rt.anchoredPosition.y.ToString(inv) + ";" + c.scale.ToString(inv));
        }
        PlayerPrefs.Save();
    }
}
