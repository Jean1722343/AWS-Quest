using UnityEngine;

/// <summary>
/// Cody, el cocodrilo: modelo 3D hecho de piezas y animación procedural
/// (caminar, combos, esquivar, hechizos, golpes y 6 emotes).
/// </summary>
public class Cody : MonoBehaviour
{
    public enum State { Normal, Attack, Dodge, Cast, Hurt, Down, Emote }

    public static readonly string[] EmoteNames = { "Hola", "Sígueme", "Baile del Deploy", "¡Idea!", "Celebrar", "Floss en la nube" };

    /// <summary>Un aspecto de Cody: color de piel, de las escamas oscuras, de la panza y del contorno.</summary>
    public class SkinDef
    {
        public string name;
        public Color skin, dark, belly, stripe;
        public SkinDef(string name, Color skin, Color dark, Color belly, Color stripe) { this.name = name; this.skin = skin; this.dark = dark; this.belly = belly; this.stripe = stripe; }
    }

    /// <summary>Aspectos disponibles (Menú > Ajustes). Los demás jugadores te ven con el que elijas.</summary>
    public static readonly SkinDef[] Skins =
    {
        new SkinDef("Clásico", new Color(0.37f, 0.74f, 0.6f), new Color(0.2f, 0.5f, 0.42f), new Color(0.99f, 0.81f, 0.3f), new Color(0.86f, 0.6f, 0.2f)),
        new SkinDef("Azul nube", new Color(0.36f, 0.62f, 0.92f), new Color(0.18f, 0.36f, 0.68f), new Color(0.93f, 0.96f, 1f), new Color(0.55f, 0.72f, 0.95f)),
        new SkinDef("Naranja AWS", new Color(1f, 0.6f, 0.16f), new Color(0.72f, 0.34f, 0.06f), new Color(1f, 0.93f, 0.72f), new Color(0.55f, 0.3f, 0.1f)),
        new SkinDef("Morado Lambda", new Color(0.62f, 0.46f, 0.92f), new Color(0.36f, 0.23f, 0.62f), new Color(1f, 0.85f, 0.45f), new Color(0.85f, 0.55f, 0.25f)),
        new SkinDef("Rosa chicle", new Color(0.96f, 0.56f, 0.74f), new Color(0.7f, 0.3f, 0.5f), new Color(1f, 0.95f, 0.86f), new Color(0.9f, 0.6f, 0.6f)),
        new SkinDef("Rojo alerta", new Color(0.88f, 0.3f, 0.28f), new Color(0.55f, 0.12f, 0.14f), new Color(1f, 0.86f, 0.5f), new Color(0.8f, 0.5f, 0.2f)),
        new SkinDef("Sombra", new Color(0.3f, 0.34f, 0.44f), new Color(0.15f, 0.17f, 0.25f), new Color(0.5f, 0.9f, 0.85f), new Color(0.3f, 0.65f, 0.7f)),
        new SkinDef("Dorado", new Color(0.96f, 0.78f, 0.28f), new Color(0.68f, 0.48f, 0.1f), new Color(1f, 0.97f, 0.85f), new Color(0.75f, 0.5f, 0.15f)),
    };

    /// <summary>Aspecto con el que se está pintando ahora (-1: el elegido por el jugador).</summary>
    static int painting = -1;

    /// <summary>Aspecto elegido por el jugador de este dispositivo.</summary>
    public static int Selected
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("codyskin", 0), 0, Skins.Length - 1); }
        set { PlayerPrefs.SetInt("codyskin", Mathf.Clamp(value, 0, Skins.Length - 1)); }
    }

    static SkinDef Pal { get { return Skins[painting >= 0 ? painting : Selected]; } }
    public static Color Skin { get { return Pal.skin; } }
    public static Color DarkSkin { get { return Pal.dark; } }
    public static Color Belly { get { return Pal.belly; } }
    public static Color Stripe { get { return Pal.stripe; } }

    // Pivotes
    Transform model, body, head, jaw, armL, armR, legL, legR, eyeLidL, eyeLidR, bulb, accessory;
    readonly Transform[] tail = new Transform[4];
    Renderer[] renderers;
    MaterialPropertyBlock block;

    public State state { get; private set; }
    float stateTime, stateLength;
    /// <summary>Se anima aunque el juego esté en pausa (Cody saluda en la pantalla de título).</summary>
    public bool unscaled;
    int attackIndex, emote;
    float move;          // 0..1
    float walkPhase;
    float flash;
    float blinkTimer = 3f;

    public bool Busy { get { return state == State.Attack || state == State.Dodge || state == State.Cast || state == State.Down; } }
    public int CurrentEmote { get { return state == State.Emote ? emote : -1; } }
    public int AnimCode { get { return (int)state; } }

    static Mesh bodyMesh, headMesh, jawMesh;
    // Mallas ya pintadas de cada aspecto (cuerpo, cabeza, mandíbula): la forma se calcula una sola vez
    static readonly Mesh[][] skinMeshes = new Mesh[Skins.Length][];
    int skinIndex;
    MeshFilter bodyFilter, headFilter, jawFilter;
    readonly System.Collections.Generic.List<Renderer> skinParts = new System.Collections.Generic.List<Renderer>(), darkParts = new System.Collections.Generic.List<Renderer>();

    static Color PaintJaw(Vector3 p)
    {
        // Interior de la boca rosado (lengua) con borde crema; por fuera, piel
        if (p.y <= 0f) return Color.Lerp(Skin, Color.white, 0.1f);
        float inner = SS(0.3f, 0.18f, Mathf.Abs(p.x)) * SS(0.95f, 0.75f, p.z);
        return Color.Lerp(Belly, new Color(0.95f, 0.45f, 0.5f), inner);
    }

    static Mesh Repaint(Mesh src, int part)
    {
        var m = Instantiate(src);
        var v = m.vertices;
        var c = new Color[v.Length];
        for (int i = 0; i < v.Length; i++) c[i] = part == 2 ? PaintJaw(v[i]) : Paint(v[i], part == 0);
        m.colors = c;
        return m;
    }

    /// <summary>Mallas de Cody pintadas con un aspecto.</summary>
    static Mesh[] MeshesFor(int skin)
    {
        if (skinMeshes[skin] != null && skinMeshes[skin][0] != null) return skinMeshes[skin];
        int before = painting;
        painting = skin;
        if (bodyMesh == null) BuildMeshes();
        skinMeshes[skin] = new[] { Repaint(bodyMesh, 0), Repaint(headMesh, 1), Repaint(jawMesh, 2) };
        painting = before;
        return skinMeshes[skin];
    }

    /// <summary>Cambia el aspecto de este Cody sin reconstruirlo.</summary>
    public void SetSkin(int skin)
    {
        skin = Mathf.Clamp(skin, 0, Skins.Length - 1);
        if (skin == skinIndex || bodyFilter == null) return;
        skinIndex = skin;
        var meshes = MeshesFor(skin);
        bodyFilter.sharedMesh = meshes[0];
        headFilter.sharedMesh = meshes[1];
        jawFilter.sharedMesh = meshes[2];
        Material a = Mat.Character(Skins[skin].skin, 0.025f), b = Mat.Character(Skins[skin].dark, 0.02f);
        foreach (var r in skinParts) if (r != null) r.sharedMaterial = a;
        foreach (var r in darkParts) if (r != null) r.sharedMaterial = b;
    }

    /// <summary>Transición suave de 0 a 1 cuando x pasa de e0 a e1 (como smoothstep en los shaders; admite e0 > e1).</summary>
    static float SS(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    static Color Paint(Vector3 p, bool bodyPart)
    {
        if (!bodyPart) return PaintHead(p);
        // Base con degradado: la espalda más oscura y el frente más claro
        float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, -0.45f, p.z));
        Color c = Color.Lerp(Color.Lerp(Skin, Color.white, 0.1f), Color.Lerp(Skin, DarkSkin, 0.42f), back);

        // Escamas en rombo por la espalda y los costados
        if (p.z < 0.1f)
        {
            float ang = Mathf.Atan2(p.x, -p.z);
            float row = p.y * 5.2f;
            float u = ang * 3f + (Mathf.FloorToInt(row) % 2 == 0 ? 0f : 0.5f);
            float fx = Mathf.Abs(Mathf.Repeat(u, 1f) - 0.5f), fy = Mathf.Abs(Mathf.Repeat(row, 1f) - 0.5f);
            float scale = SS(0.46f, 0.3f, fx + fy);
            c = Color.Lerp(c, Color.Lerp(DarkSkin, Color.black, 0.15f), scale * 0.62f * Mathf.Max(back, 0.35f));
        }

        // Panza: placas amarillas con borde suave, líneas entre placas y un brillo en el centro
        float front = Mathf.InverseLerp(0.1f, 0.32f, p.z - Mathf.Abs(p.x) * 0.35f);
        if (p.y < 1.28f && front > 0f)
        {
            float t = Mathf.SmoothStep(0f, 1f, front);
            float band = Mathf.Repeat(p.y * 5.2f + 0.3f, 1f);
            Color bellyCol = Color.Lerp(Belly, Color.white, 0.22f * Mathf.Clamp01(1f - Mathf.Abs(p.x) * 2.4f));
            bellyCol = Color.Lerp(bellyCol, new Color(0.8f, 0.5f, 0.12f), SS(0.3f, 0.14f, band));
            c = Color.Lerp(c, bellyCol, t);
            // Contorno de la panza
            c = Color.Lerp(c, Stripe, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(t - 0.45f) / 0.3f) * 0.45f);
        }
        return c;
    }

    static Color PaintHead(Vector3 p)
    {
        // Coronilla y nuca más oscuras, hocico más claro
        float top = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.42f, p.y)) * Mathf.InverseLerp(0.7f, -0.3f, p.z);
        Color c = Color.Lerp(Color.Lerp(Skin, Color.white, 0.12f), Color.Lerp(Skin, DarkSkin, 0.4f), top);
        // Labio superior de color crema (da forma a la sonrisa)
        if (p.z > 0.15f && p.y < 0.01f) c = Color.Lerp(c, Belly, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, -0.09f, p.y)) * 0.85f);
        // Pecas de escamas sobre el hocico
        Vector3[] spots = { new Vector3(0.13f, 0.24f, 0.78f), new Vector3(-0.13f, 0.24f, 0.78f), new Vector3(0f, 0.27f, 0.6f), new Vector3(0.2f, 0.21f, 0.5f), new Vector3(-0.2f, 0.21f, 0.5f) };
        foreach (var sp in spots) c = Color.Lerp(c, DarkSkin, SS(0.075f, 0.03f, Vector3.Distance(p, sp)) * 0.6f);
        // Mejillas rosadas
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            float d = Vector3.Distance(p, new Vector3(sgn * 0.41f, 0.0f, 0.2f));
            c = Color.Lerp(c, new Color(1f, 0.62f, 0.62f), SS(0.17f, 0.05f, d) * 0.5f);
        }
        return c;
    }

    static void BuildMeshes()
    {
        bodyMesh = Sdf.Build(p =>
        {
            float lower = Sdf.Ellipsoid(p, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.66f, 0.6f));
            float chest = Sdf.Ellipsoid(p, new Vector3(0, 1.05f, 0.04f), new Vector3(0.52f, 0.5f, 0.48f));
            float belly = Sdf.Ellipsoid(p, new Vector3(0, 0.5f, 0.18f), new Vector3(0.56f, 0.58f, 0.5f));
            float neck = Sdf.Ellipsoid(p, new Vector3(0, 1.38f, 0.06f), new Vector3(0.36f, 0.2f, 0.36f));
            return Sdf.SMin(Sdf.SMin(Sdf.SMin(lower, chest, 0.28f), belly, 0.15f), neck, 0.12f);
        }, p => Paint(p, true), new Vector3(-0.8f, -0.25f, -0.75f), new Vector3(0.8f, 1.65f, 0.8f), 0.036f);

        headMesh = Sdf.Build(p =>
        {
            float cranium = Sdf.Ellipsoid(p, new Vector3(0, 0.12f, 0), new Vector3(0.48f, 0.38f, 0.45f));
            float snout = Sdf.Ellipsoid(p, new Vector3(0, 0.06f, 0.62f), new Vector3(0.38f, 0.21f, 0.64f));
            float tip = Sdf.Ellipsoid(p, new Vector3(0, 0.13f, 1.08f), new Vector3(0.27f, 0.15f, 0.22f));
            float nose = Mathf.Min(Sdf.Sphere(p, new Vector3(0.13f, 0.25f, 1.13f), 0.09f), Sdf.Sphere(p, new Vector3(-0.13f, 0.25f, 1.13f), 0.09f));
            float brows = Mathf.Min(Sdf.Ellipsoid(p, new Vector3(0.24f, 0.34f, 0.1f), new Vector3(0.2f, 0.15f, 0.17f)),
                                    Sdf.Ellipsoid(p, new Vector3(-0.24f, 0.34f, 0.1f), new Vector3(0.2f, 0.15f, 0.17f)));
            float d = Sdf.SMin(cranium, snout, 0.18f);
            d = Sdf.SMin(d, tip, 0.1f);
            d = Sdf.SMin(d, nose, 0.05f);
            return Sdf.SMin(d, brows, 0.1f);
        }, p => Paint(p, false), new Vector3(-0.6f, -0.35f, -0.55f), new Vector3(0.6f, 0.75f, 1.35f), 0.03f);

        jawMesh = Sdf.Build(p =>
        {
            return Sdf.Ellipsoid(p, new Vector3(0, -0.05f, 0.45f), new Vector3(0.36f, 0.13f, 0.56f));
        }, PaintJaw, new Vector3(-0.45f, -0.25f, -0.2f), new Vector3(0.45f, 0.15f, 1.1f), 0.03f);
    }

    /// <summary>Construye a Cody. accent = color del pañuelo (distingue a los jugadores en multijugador).</summary>
    public static Cody Build(Transform root, Color accent, bool showAccessory = true, int skin = -1)
    {
        var c = root.gameObject.AddComponent<Cody>();
        c.skinIndex = Mathf.Clamp(skin < 0 ? Selected : skin, 0, Skins.Length - 1);
        painting = c.skinIndex;
        c.Construct(accent, showAccessory);
        painting = -1;
        return c;
    }

    void Construct(Color accent, bool showAccessory)
    {
        Material skin = Mat.Character(Skin, 0.025f);
        Material dark = Mat.Character(DarkSkin, 0.02f);
        Material belly = Mat.Character(Belly, 0.02f);
        Material stripe = Mat.Character(Stripe, 0f);
        Material white = Mat.Character(Color.white, 0.02f);
        Material black = Mat.Character(new Color(0.05f, 0.05f, 0.08f), 0f);
        Material tooth = Mat.Character(new Color(1f, 1f, 0.97f), 0.01f);

        model = Geo.Pivot(transform, "Model", Vector3.zero);
        body = Geo.Pivot(model, "Body", new Vector3(0, 0.55f, 0));

        // Cuerpo, panza y cabeza: mallas orgánicas de una sola pieza (ver Sdf.cs)
        var meshes = MeshesFor(skinIndex);
        Material vc = Mat.CharacterVC(0.022f);
        bodyFilter = Geo.Mesh(meshes[0], body, "Cuerpo", Vector3.zero, Vector3.one, vc).GetComponent<MeshFilter>();

        // Púas en la espalda
        for (int i = 0; i < 5; i++)
        {
            float y = 1.35f - i * 0.28f;
            float z = -0.35f - i * 0.06f;
            Geo.ConeObj(body, new Vector3(0, y, z), new Vector3(0.2f, 0.32f, 0.2f), dark, new Vector3(-110 + i * 6, 0, 0));
        }

        // Cabeza: cráneo redondo, hocico largo, mandíbula articulada, ojos grandes con párpados.
        head = Geo.Pivot(body, "Head", new Vector3(0, 1.45f, 0.08f));
        headFilter = Geo.Mesh(meshes[1], head, "Cabeza", Vector3.zero, Vector3.one, vc).GetComponent<MeshFilter>();
        for (int s = -1; s <= 1; s += 2)
            Geo.Ball(head, new Vector3(s * 0.13f, 0.33f, 1.2f), new Vector3(0.07f, 0.04f, 0.07f), black);
        // Dientes del maxilar superior (sonrisa pícara)
        for (int i = 0; i < 5; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float z = 0.45f + i * 0.17f;
                Geo.ConeObj(head, new Vector3(s * (0.33f - i * 0.03f), -0.08f, z), new Vector3(0.1f, 0.14f, 0.1f), tooth, new Vector3(180, 0, 0));
            }
        jaw = Geo.Pivot(head, "Jaw", new Vector3(0, -0.1f, 0.15f));
        jawFilter = Geo.Mesh(meshes[2], jaw, "Mandíbula", Vector3.zero, Vector3.one, vc).GetComponent<MeshFilter>();

        for (int s = -1; s <= 1; s += 2)
        {
            var eye = Geo.Pivot(head, s < 0 ? "EyeL" : "EyeR", new Vector3(s * 0.23f, 0.52f, 0.2f));
            Geo.Ball(eye, Vector3.zero, new Vector3(0.44f, 0.5f, 0.4f), white);
            Geo.Ball(eye, new Vector3(-s * 0.03f, -0.03f, 0.18f), new Vector3(0.2f, 0.22f, 0.08f), black);
            Geo.Ball(eye, new Vector3(-s * 0.06f, 0.04f, 0.215f), new Vector3(0.06f, 0.06f, 0.02f), white);
            var lid = Geo.Pivot(eye, "Lid", Vector3.zero);
            Geo.Ball(lid, new Vector3(0, 0.17f, 0.02f), new Vector3(0.47f, 0.2f, 0.43f), skin);
            Geo.Box(lid, new Vector3(0, 0.29f, 0.06f), new Vector3(0.38f, 0.07f, 0.2f), dark, new Vector3(0, 0, s * 14));
            if (s < 0) eyeLidL = lid; else eyeLidR = lid;
        }

        // Foco de la idea (emote ¡Idea!)
        bulb = Geo.Pivot(head, "Bulb", new Vector3(0, 1.25f, 0.1f));
        Geo.Ball(bulb, Vector3.zero, Vector3.one * 0.6f, Mat.Character(new Color(1f, 0.9f, 0.3f), 0.02f, new Color(1f, 0.75f, 0.1f)));
        Geo.Cyl(bulb, new Vector3(0, -0.3f, 0), new Vector3(0.2f, 0.1f, 0.2f), Mat.Character(new Color(0.3f, 0.32f, 0.4f), 0.01f));
        for (int k = 0; k < 6; k++)
        {
            float a = (k * 36f - 90f) * Mathf.Deg2Rad;
            Geo.Box(bulb, new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f + 0.05f, 0), new Vector3(0.05f, 0.18f, 0.05f),
                    Mat.Character(new Color(1f, 0.85f, 0.2f), 0f, new Color(1f, 0.7f, 0.1f)), new Vector3(0, 0, k * 36f));
        }
        bulb.gameObject.SetActive(false);

        // Brazos (mano oscura con dedos)
        armL = Geo.Pivot(body, "ArmL", new Vector3(-0.55f, 1.05f, 0.1f));
        armR = Geo.Pivot(body, "ArmR", new Vector3(0.55f, 1.05f, 0.1f));
        foreach (var arm in new[] { armL, armR })
        {
            float s = arm == armL ? -1f : 1f;
            Geo.Caps(arm, new Vector3(s * 0.08f, -0.25f, 0), new Vector3(0.26f, 0.3f, 0.26f), skin);
            Geo.Ball(arm, new Vector3(s * 0.1f, -0.55f, 0.04f), new Vector3(0.26f, 0.22f, 0.26f), dark);
            // Tres dedos
            for (int f = -1; f <= 1; f++)
                Geo.Caps(arm, new Vector3(s * 0.1f + f * 0.08f, -0.71f, 0.1f + (f == 0 ? 0.03f : 0f)), new Vector3(0.075f, 0.1f, 0.075f), dark, new Vector3(20f, 0, f * -14f));
        }

        // Piernas cortas y pies
        legL = Geo.Pivot(model, "LegL", new Vector3(-0.35f, 0.55f, 0));
        legR = Geo.Pivot(model, "LegR", new Vector3(0.35f, 0.55f, 0));
        foreach (var leg in new[] { legL, legR })
        {
            Geo.Caps(leg, new Vector3(0, -0.25f, 0), new Vector3(0.32f, 0.28f, 0.32f), skin);
            Geo.Ball(leg, new Vector3(0, -0.5f, 0.12f), new Vector3(0.34f, 0.16f, 0.5f), dark);
            // Garras
            for (int f = -1; f <= 1; f++)
                Geo.ConeObj(leg, new Vector3(f * 0.1f, -0.52f, 0.36f), new Vector3(0.07f, 0.11f, 0.07f), tooth, new Vector3(90f, 0, 0));
        }

        // Cola articulada con púas
        Transform parent = body;
        Vector3 offset = new Vector3(0, 0.2f, -0.55f);
        for (int i = 0; i < 4; i++)
        {
            tail[i] = Geo.Pivot(parent, "Tail" + i, offset);
            // Segmentos alargados que se solapan y se afinan: una cola continua, sin bultos
            float s0 = 0.56f - i * 0.11f;
            // Dos tramos por hueso, con radios intermedios, para que el grosor baje poco a poco
            Geo.Caps(tail[i], new Vector3(0, -0.02f, -0.12f), new Vector3(s0, 0.28f, s0 * 0.82f), skin, new Vector3(90, 0, 0));
            Geo.Caps(tail[i], new Vector3(0, -0.02f, -0.32f), new Vector3(s0 - 0.055f, 0.28f, (s0 - 0.055f) * 0.82f), skin, new Vector3(90, 0, 0));
            Geo.ConeObj(tail[i], new Vector3(0, s0 * 0.38f, -0.22f), new Vector3(0.1f, 0.18f, 0.1f), dark, new Vector3(-120, 0, 0));
            if (i == 3) Geo.ConeObj(tail[i], new Vector3(0, -0.02f, -0.62f), new Vector3(0.2f, 0.32f, 0.17f), skin, new Vector3(-90, 0, 0));
            parent = tail[i];
            offset = new Vector3(0, -0.03f, -0.4f + i * 0.04f);
        }

        // Pañuelo del jugador (color distinto para cada jugador en línea)
        if (showAccessory)
        {
            accessory = Geo.Pivot(body, "Bandana", new Vector3(0, 1.3f, 0));
            Geo.Cyl(accessory, Vector3.zero, new Vector3(0.95f, 0.07f, 0.88f), Mat.Character(accent, 0.015f), new Vector3(-8, 0, 0));
            Geo.Box(accessory, new Vector3(0.18f, -0.12f, -0.45f), new Vector3(0.22f, 0.3f, 0.05f), Mat.Character(accent, 0.015f), new Vector3(10, 20, -20));
        }

        renderers = GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
        // Piezas de piel y de escama oscura, para poder cambiar de aspecto sin reconstruir el modelo
        foreach (var r in renderers)
        {
            if (r.sharedMaterial == skin) skinParts.Add(r);
            else if (r.sharedMaterial == dark) darkParts.Add(r);
        }
    }

    // ------------------------------------------------------------------ Armaduras visibles

    readonly System.Collections.Generic.List<GameObject> armorParts = new System.Collections.Generic.List<GameObject>();
    string armorKey = "";
    Transform cape;

    /// <summary>Dibuja sobre Cody las armaduras de AWS equipadas.</summary>
    public void SetArmor(System.Collections.Generic.IList<string> ids)
    {
        string key = ids == null ? "" : string.Join(",", System.Linq.Enumerable.ToArray(ids));
        if (key == armorKey) return;
        armorKey = key;
        foreach (var g in armorParts) if (g != null) Destroy(g);
        armorParts.Clear();
        cape = null;
        if (ids == null) return;
        Material gold = Mat.Character(new Color(1f, 0.8f, 0.3f), 0.012f, new Color(0.3f, 0.2f, 0f));
        foreach (var id in ids)
        {
            var def = Story.Armor(id);
            if (def == null) continue;
            Material m = Mat.Character(def.color, 0.015f);
            Material mDark = Mat.Character(def.color * 0.6f, 0.012f);
            switch (id)
            {
                case "iam":   // casco
                {
                    var h = Geo.Pivot(head, "Casco IAM", Vector3.zero);
                    // Detrás de los ojos, para no taparlos
                    Geo.Ball(h, new Vector3(0, 0.62f, -0.28f), new Vector3(0.92f, 0.56f, 0.7f), m);
                    Geo.Box(h, new Vector3(0, 0.48f, -0.32f), new Vector3(0.98f, 0.1f, 0.42f), mDark);
                    Geo.ConeObj(h, new Vector3(0, 0.95f, -0.3f), new Vector3(0.12f, 0.35f, 0.4f), gold, new Vector3(-20, 0, 0));
                    armorParts.Add(h.gameObject);
                    break;
                }
                case "vpc":   // peto y hombreras
                {
                    var c = Geo.Pivot(body, "Peto VPC", Vector3.zero);
                    // Cinturón con hebilla y tirantes cruzados (la panza amarilla sigue a la vista)
                    Geo.Cyl(c, new Vector3(0, 0.42f, 0.02f), new Vector3(1.32f, 0.09f, 1.24f), m);
                    Geo.Box(c, new Vector3(0, 0.42f, 0.64f), new Vector3(0.26f, 0.22f, 0.06f), gold);
                    for (int sd = -1; sd <= 1; sd += 2)
                        Geo.Box(c, new Vector3(sd * 0.3f, 0.95f, 0.5f), new Vector3(0.11f, 1.05f, 0.06f), m, new Vector3(-14, 0, sd * 28));
                    armorParts.Add(c.gameObject);
                    foreach (var arm in new[] { armL, armR })
                    {
                        var pad = Geo.Pivot(arm, "Hombrera", Vector3.zero);
                        Geo.Ball(pad, new Vector3(arm == armL ? -0.05f : 0.05f, 0.04f, 0), new Vector3(0.42f, 0.3f, 0.42f), m);
                        armorParts.Add(pad.gameObject);
                    }
                    break;
                }
                case "waf":   // escudo en el brazo izquierdo
                {
                    var sh = Geo.Pivot(armL, "Escudo WAF", new Vector3(-0.22f, -0.42f, 0.12f));
                    Geo.Cyl(sh, Vector3.zero, new Vector3(0.75f, 0.05f, 0.75f), m, new Vector3(0, 0, 90));
                    Geo.Cyl(sh, new Vector3(-0.04f, 0, 0), new Vector3(0.5f, 0.05f, 0.5f), Mat.Character(Color.white, 0.01f), new Vector3(0, 0, 90));
                    Geo.Box(sh, new Vector3(-0.07f, 0, 0), new Vector3(0.04f, 0.32f, 0.1f), m);
                    Geo.Box(sh, new Vector3(-0.07f, 0, 0), new Vector3(0.04f, 0.1f, 0.32f), m);
                    armorParts.Add(sh.gameObject);
                    break;
                }
                case "cloudfront":   // botas con alitas
                    foreach (var leg in new[] { legL, legR })
                    {
                        var bt = Geo.Pivot(leg, "Bota", Vector3.zero);
                        Geo.Ball(bt, new Vector3(0, -0.46f, 0.12f), new Vector3(0.4f, 0.24f, 0.56f), m);
                        float sx = leg == legL ? -1f : 1f;
                        Geo.Box(bt, new Vector3(sx * 0.22f, -0.36f, -0.05f), new Vector3(0.04f, 0.18f, 0.3f), Mat.Character(Color.white, 0.01f), new Vector3(20, sx * 25, 0));
                        armorParts.Add(bt.gameObject);
                    }
                    break;
                case "autoscaling":   // capa
                {
                    cape = Geo.Pivot(body, "Capa", new Vector3(0, 1.3f, -0.4f));
                    Geo.Box(cape, new Vector3(0, -0.55f, -0.05f), new Vector3(0.95f, 1.1f, 0.06f), m);
                    Geo.Box(cape, new Vector3(0, -1.08f, -0.05f), new Vector3(0.97f, 0.08f, 0.07f), gold);
                    armorParts.Add(cape.gameObject);
                    break;
                }
                case "multiaz":   // amuleto
                {
                    var a = Geo.Pivot(body, "Amuleto", new Vector3(0, 1.12f, 0.66f));
                    Geo.Ball(a, Vector3.zero, Vector3.one * 0.18f, Mat.Character(def.color, 0.01f, def.color * 0.6f));
                    Geo.Cyl(a, new Vector3(0, 0.02f, -0.02f), new Vector3(0.26f, 0.02f, 0.26f), gold, new Vector3(90, 0, 0));
                    armorParts.Add(a.gameObject);
                    break;
                }
            }
        }
        SyncLayers();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    void SyncLayers()
    {
        int layer = gameObject.layer;
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    GameObject weaponModel;
    string weaponId = "";

    /// <summary>Muestra el arma equipada en la mano derecha.</summary>
    public void SetWeapon(string id)
    {
        if (id == weaponId) return;
        weaponId = id;
        if (weaponModel != null) Destroy(weaponModel);
        weaponModel = Weapons.BuildModel(armR, Weapons.Get(id));
        SyncLayers();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    /// <summary>Cambia el color del pañuelo (clase del jugador).</summary>
    public void SetAccent(Color c)
    {
        if (accessory == null) return;
        foreach (var r in accessory.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat.Character(c, 0.015f);
    }

    // ------------------------------------------------------------------ Órdenes de animación

    public void SetMove(float speed01) { move = Mathf.Clamp01(speed01); }

    // Movimiento más natural: velocidad suavizada, inclinación en las curvas, miradas y salto
    float moveS, lookYaw, lookGoal, lookTimer = 2f, bank, lastYaw, airT;
    bool air;
    public void SetAir(bool inAir) { air = inAir; }
    bool swim, dive;
    float swimT;
    public void SetSwim(bool s, bool d) { swim = s; dive = d; }

    void Enter(State s, float length)
    {
        state = s;
        stateTime = 0f;
        stateLength = length;
        bulb.gameObject.SetActive(false);
    }

    public void PlayAttack(int index) { attackIndex = index; Enter(State.Attack, index == 2 ? 0.5f : index == 4 ? 0.45f : 0.34f); }
    public void PlayDodge() { Enter(State.Dodge, 0.42f); }
    public void PlayCast() { Enter(State.Cast, 0.45f); }
    public void PlayHurt() { if (state != State.Down) Enter(State.Hurt, 0.3f); flash = 1f; }
    public void SetDown(bool down) { if (down) Enter(State.Down, 999f); else Enter(State.Normal, 0f); }

    public void PlayEmote(int id)
    {
        Enter(State.Emote, 4.5f);
        emote = Mathf.Clamp(id, 0, EmoteNames.Length - 1);
        if (emote == 3) bulb.gameObject.SetActive(true);
    }

    public void StopEmote()
    {
        if (state == State.Emote) Enter(State.Normal, 0f);
    }

    /// <summary>Aplica el estado recibido por red (jugadores remotos).</summary>
    public void ApplyRemote(int anim, int emoteId)
    {
        if (anim == (int)State.Emote) { if (state != State.Emote || emote != emoteId) PlayEmote(emoteId); }
        else if (state == State.Emote) StopEmote();
    }

    // ------------------------------------------------------------------ Animación procedural

    void Update()
    {
        float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        stateTime += dt;
        if (state != State.Normal && state != State.Down && stateTime >= stateLength) Enter(State.Normal, 0f);

        moveS = Mathf.Lerp(moveS, move, 1f - Mathf.Exp(-dt * 7f));
        float mv = moveS;
        walkPhase += dt * Mathf.Lerp(0f, 12f, mv) * (mv > 0.85f ? 1.15f : 1f);
        float t = unscaled ? Time.unscaledTime : Time.time;
        float s = Mathf.Sin(walkPhase);
        float c2 = Mathf.Cos(walkPhase);
        float bounce = Mathf.Abs(Mathf.Sin(walkPhase)) * mv;
        float run = Mathf.Clamp01((mv - 0.85f) / 0.15f);

        // Inclinación en las curvas según la velocidad de giro
        float yaw = transform.eulerAngles.y;
        float yawVel = dt > 0f ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0f;
        lastYaw = yaw;
        bank = Mathf.Lerp(bank, Mathf.Clamp(-yawVel * 0.04f, -14f, 14f) * mv, 1f - Mathf.Exp(-dt * 6f));

        // Miradas ocasionales en reposo
        lookTimer -= dt;
        if (lookTimer <= 0f) { lookTimer = 2f + Random.value * 3.5f; lookGoal = Random.value < 0.35f ? 0f : Random.Range(-28f, 28f); }
        lookYaw = Mathf.Lerp(lookYaw, lookGoal * (1f - mv), 1f - Mathf.Exp(-dt * 3f));
        float breathe = Mathf.Sin(t * 1.9f);
        float sway = Mathf.Sin(t * 0.75f);

        // Valores por defecto (reposo + caminar/correr)
        Vector3 modelPos = new Vector3(sway * 0.03f * (1f - mv), bounce * (0.13f + run * 0.08f), 0);
        Vector3 modelRot = Vector3.zero;
        Vector3 bodyRot = new Vector3(mv * 8f + run * 12f + breathe * 1.2f * (1f - mv), s * 7f * mv, c2 * 3f * mv + bank + sway * 2f * (1f - mv));
        Vector3 bodyScale = new Vector3(1f - breathe * 0.012f, 1f + breathe * 0.025f, 1f - breathe * 0.012f);
        Vector3 headRot = new Vector3(-mv * 5f - run * 8f + breathe * 1.5f * (1f - mv), lookYaw - s * 6f * mv, -bank * 0.4f);
        float jawOpen = run * 6f;
        float armSwing = 40f + run * 25f;
        Vector3 armLRot = new Vector3(-Mathf.Sin(walkPhase - 0.4f) * armSwing * mv - run * 15f, 0, -8f - mv * 6f + breathe * 2f);
        Vector3 armRRot = new Vector3(Mathf.Sin(walkPhase - 0.4f) * armSwing * mv - run * 15f, 0, 8f + mv * 6f - breathe * 2f);
        float legSwing = 38f + run * 14f;
        Vector3 legLRot = new Vector3(s * legSwing * mv - Mathf.Max(0f, c2) * 18f * mv, 0, 0);
        Vector3 legRRot = new Vector3(-s * legSwing * mv - Mathf.Max(0f, -c2) * 18f * mv, 0, 0);
        float tailWag = Mathf.Sin(t * 2.2f) * 10f + Mathf.Sin(walkPhase) * 18f * mv - bank * 1.5f;
        float lid = 0.05f;

        // Nadando: cuerpo horizontal, brazadas alternas y patadas; buceando, más inclinado hacia abajo
        swimT = Mathf.MoveTowards(swimT, swim ? 1f : 0f, dt * 4f);
        if (swimT > 0f && state == State.Normal)
        {
            float st = t * (4f + mv * 3f);
            float stroke = Mathf.Sin(st);
            modelRot = Vector3.Lerp(modelRot, new Vector3(dive ? 80f : 62f, 0, Mathf.Sin(st * 0.5f) * 6f), swimT);
            modelPos = Vector3.Lerp(modelPos, new Vector3(0, 0.5f, 0), swimT);
            armLRot = Vector3.Lerp(armLRot, new Vector3(-90f + stroke * 80f, 0, -30f), swimT);
            armRRot = Vector3.Lerp(armRRot, new Vector3(-90f - stroke * 80f, 0, 30f), swimT);
            legLRot = Vector3.Lerp(legLRot, new Vector3(Mathf.Sin(st * 2f) * 28f, 0, 0), swimT);
            legRRot = Vector3.Lerp(legRRot, new Vector3(-Mathf.Sin(st * 2f) * 28f, 0, 0), swimT);
            headRot = Vector3.Lerp(headRot, new Vector3(dive ? -10f : -45f, 0, 0), swimT);
            tailWag = Mathf.Lerp(tailWag, Mathf.Sin(st * 1.5f) * 35f, swimT);
        }

        // En el aire: piernas recogidas y brazos arriba
        airT = Mathf.MoveTowards(airT, air ? 1f : 0f, dt * 6f);
        if (airT > 0f && state == State.Normal)
        {
            legLRot = Vector3.Lerp(legLRot, new Vector3(-45f, 0, -6f), airT);
            legRRot = Vector3.Lerp(legRRot, new Vector3(-30f, 0, 6f), airT);
            armLRot = Vector3.Lerp(armLRot, new Vector3(-150f, 0, -35f), airT);
            armRRot = Vector3.Lerp(armRRot, new Vector3(-150f, 0, 35f), airT);
            bodyScale = Vector3.Lerp(bodyScale, new Vector3(0.94f, 1.08f, 0.94f), airT);
            jawOpen = Mathf.Lerp(jawOpen, 18f, airT);
        }

        float p = stateLength > 0f ? Mathf.Clamp01(stateTime / stateLength) : 0f;
        switch (state)
        {
            case State.Attack:
                if (attackIndex == 0)
                {   // zarpazo con el brazo derecho
                    armRRot = new Vector3(-120f + 200f * Ease(p), 0, 30f);
                    bodyRot = new Vector3(10f, Mathf.Lerp(-30f, 35f, Ease(p)), 0);
                    jawOpen = 15f;
                }
                else if (attackIndex == 1)
                {   // mordisco
                    float lunge = Mathf.Sin(p * Mathf.PI);
                    modelPos += new Vector3(0, 0, lunge * 0.5f);
                    headRot = new Vector3(-20f + lunge * 30f, 0, 0);
                    jawOpen = p < 0.5f ? 45f * (p / 0.5f) : 45f * (1f - (p - 0.5f) / 0.5f);
                    bodyRot = new Vector3(25f * lunge, 0, 0);
                }
                else if (attackIndex == 3)
                {   // patada frontal
                    float kick = Mathf.Sin(p * Mathf.PI);
                    legRRot = new Vector3(-110f * kick, 0, 0);
                    legLRot = new Vector3(10f * kick, 0, 0);
                    bodyRot = new Vector3(-18f * kick, 0, 0);
                    armLRot = new Vector3(-40f * kick, 0, -40f * kick);
                    armRRot = new Vector3(30f * kick, 0, 30f * kick);
                    modelPos += new Vector3(0, kick * 0.15f, 0);
                    tailWag = 25f * kick;
                }
                else if (attackIndex == 4)
                {   // patada voladora: cuerpo inclinado y pierna estirada
                    float e = Ease(Mathf.Min(1f, p * 2.5f));
                    modelRot = new Vector3(-55f * e, 0, -10f * e);
                    legRRot = new Vector3(-95f * e, 0, 0);
                    legLRot = new Vector3(40f * e, 0, 0);
                    armLRot = new Vector3(-30f, 0, -70f * e);
                    armRRot = new Vector3(-30f, 0, 70f * e);
                    jawOpen = 30f * e;
                }
                else
                {   // giro de cola
                    modelRot = new Vector3(0, -360f * Ease(p), 0);
                    tailWag = 40f;
                    modelPos += new Vector3(0, Mathf.Sin(p * Mathf.PI) * 0.4f, 0);
                    armLRot = new Vector3(0, 0, -70f);
                    armRRot = new Vector3(0, 0, 70f);
                }
                break;

            case State.Dodge:
                modelRot = new Vector3(360f * Ease(p), 0, 0);
                modelPos += new Vector3(0, Mathf.Sin(p * Mathf.PI) * 0.5f + 0.4f, 0);
                bodyScale = new Vector3(1.1f, 0.85f, 1.1f);
                armLRot = armRRot = new Vector3(-60f, 0, 0);
                legLRot = legRRot = new Vector3(-70f, 0, 0);
                break;

            case State.Cast:
                armLRot = new Vector3(-100f, 0, -20f);
                armRRot = new Vector3(-100f, 0, 20f);
                jawOpen = 25f * Mathf.Sin(p * Mathf.PI);
                bodyRot = new Vector3(-8f, 0, 0);
                lid = 0.35f;
                break;

            case State.Hurt:
                bodyRot = new Vector3(-25f * Mathf.Sin(p * Mathf.PI), 0, 0);
                headRot = new Vector3(-20f, 0, 0);
                jawOpen = 25f;
                break;

            case State.Down:
                modelRot = new Vector3(-85f * Mathf.Clamp01(stateTime * 3f), 0, 0);
                modelPos = new Vector3(0, 0.3f, 0);
                lid = 1f;
                break;

            case State.Emote:
                AnimateEmote(t, ref modelPos, ref modelRot, ref bodyRot, ref headRot, ref jawOpen, ref armLRot, ref armRRot,
                             ref legLRot, ref legRRot, ref tailWag, ref lid);
                break;
        }

        // Parpadeo
        blinkTimer -= dt;
        if (blinkTimer < 0f) blinkTimer = 2.5f + Random.value * 3f;
        if (blinkTimer < 0.12f) lid = 1f;

        float k = 1f - Mathf.Exp(-dt * 18f);
        float kLimb = 1f - Mathf.Exp(-dt * 11f);   // brazos y cola con algo de retraso: movimiento secundario
        float kTail = 1f - Mathf.Exp(-dt * 7f);
        bool action = state != State.Normal;
        if (action) kLimb = kTail = k;
        model.localPosition = Vector3.Lerp(model.localPosition, modelPos, k);
        model.localRotation = (state == State.Dodge || state == State.Attack || state == State.Down || state == State.Emote) && swimT <= 0f
            ? Quaternion.Euler(modelRot) : Quaternion.Slerp(model.localRotation, Quaternion.Euler(modelRot), k);
        body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(bodyRot), k);
        body.localScale = Vector3.Lerp(body.localScale, bodyScale, k);
        head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(headRot), k);
        jaw.localRotation = Quaternion.Slerp(jaw.localRotation, Quaternion.Euler(jawOpen, 0, 0), k);
        armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(armLRot), kLimb);
        armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(armRRot), kLimb);
        legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(legLRot), k);
        legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(legRRot), k);
        for (int i = 0; i < tail.Length; i++)
        {
            float lag = Mathf.Sin(t * 2.2f - i * 0.7f) * 6f + Mathf.Sin(walkPhase - i * 0.8f) * 10f * mv;
            tail[i].localRotation = Quaternion.Slerp(tail[i].localRotation, Quaternion.Euler(-4f + i * 3f + bounce * 6f, tailWag * 0.35f + lag, 0), kTail);
        }
        float lidAngle = Mathf.Lerp(-10f, 70f, lid);
        eyeLidL.localRotation = Quaternion.Euler(lidAngle, 0, 0);
        eyeLidR.localRotation = Quaternion.Euler(lidAngle, 0, 0);
        if (cape != null) cape.localRotation = Quaternion.Euler(12f + mv * 30f + Mathf.Sin(t * 3f + walkPhase) * (4f + mv * 8f), 0, 0);
        if (bulb.gameObject.activeSelf) bulb.localScale = Vector3.one * (1f + Mathf.Sin(t * 8f) * 0.08f);

        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - dt * 6f);
            Mat.SetFlash(renderers, block, flash);
        }
    }

    void AnimateEmote(float t, ref Vector3 modelPos, ref Vector3 modelRot, ref Vector3 bodyRot, ref Vector3 headRot, ref float jaw,
                      ref Vector3 armL, ref Vector3 armR, ref Vector3 legL, ref Vector3 legR, ref float tailWag, ref float lid)
    {
        float w = Mathf.Sin(t * 8f);
        switch (emote)
        {
            case 0: // Hola
                armR = new Vector3(-160f, 0, 25f + w * 25f);
                headRot = new Vector3(0, 0, -10f);
                jaw = 20f;
                tailWag = w * 25f;
                break;
            case 1: // Sígueme: señala y luego hace la seña de "ven"
                if (stateTime % 2f < 1f) { armR = new Vector3(-90f, -10f, 10f); bodyRot = new Vector3(0, 25f, 0); }
                else { armR = new Vector3(-70f + w * 40f, 40f, 20f); bodyRot = new Vector3(0, -15f, 0); }
                headRot = new Vector3(0, 20f, 0);
                jaw = 12f;
                break;
            case 2: // Baile del Deploy (disco)
            {
                float b = Mathf.Sin(t * 9f);
                modelPos += new Vector3(b * 0.1f, Mathf.Abs(b) * 0.2f, 0);
                bodyRot = new Vector3(0, b * 20f, b * 12f);
                armL = b > 0 ? new Vector3(-170f, 0, -30f) : new Vector3(20f, 0, -40f);
                armR = b > 0 ? new Vector3(20f, 0, 40f) : new Vector3(-170f, 0, 30f);
                legL = new Vector3(Mathf.Max(0, b) * -40f, 0, 0);
                legR = new Vector3(Mathf.Max(0, -b) * -40f, 0, 0);
                headRot = new Vector3(0, -b * 15f, b * 10f);
                tailWag = b * 40f;
                jaw = 18f;
                break;
            }
            case 3: // ¡Idea! (la pose de Cody)
                armR = new Vector3(-170f, 0, 15f);
                armL = new Vector3(-60f, 40f, -60f);
                headRot = new Vector3(-10f, -10f, 8f);
                lid = 0.45f;
                jaw = 10f;
                modelPos += new Vector3(0, Mathf.Abs(Mathf.Sin(t * 3f)) * 0.05f, 0);
                break;
            case 4: // Celebrar: salto con giro
            {
                float cycle = (stateTime % 1.2f) / 1.2f;
                modelPos += new Vector3(0, Mathf.Sin(cycle * Mathf.PI) * 1.2f, 0);
                modelRot = new Vector3(0, cycle * 360f, 0);
                armL = new Vector3(-170f, 0, -25f);
                armR = new Vector3(-170f, 0, 25f);
                legL = legR = new Vector3(-30f * Mathf.Sin(cycle * Mathf.PI), 0, 0);
                jaw = 35f;
                tailWag = 30f;
                break;
            }
            case 5: // Floss en la nube
            {
                float f = Mathf.Sin(t * 10f);
                bodyRot = new Vector3(0, 0, -f * 12f);
                modelPos += new Vector3(-f * 0.12f, 0, 0);
                armL = new Vector3(f * 35f, 0, -20f + f * 30f);
                armR = new Vector3(f * 35f, 0, 20f + f * 30f);
                legL = new Vector3(0, 0, f * 8f);
                legR = new Vector3(0, 0, f * 8f);
                tailWag = -f * 35f;
                jaw = 10f;
                break;
            }
        }
    }

    static float Ease(float p) { return 1f - Mathf.Pow(1f - p, 3f); }
}
