using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modelos 3D descargados (Kenney, CC0): los carga de Resources/Kenney, convierte sus materiales
/// al sombreado anime del juego y los escala a tamaño de mundo.
/// </summary>
public static class Props
{
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

    public static bool Has(string path) { return Load(path) != null; }

    static GameObject Load(string path)
    {
        GameObject g;
        if (!prefabs.TryGetValue(path, out g))
        {
            g = Resources.Load<GameObject>(path.StartsWith("Monsters/") || path.StartsWith("Quaternius/") || path.StartsWith("KenneyChars/") ? path : "Kenney/" + path);
            prefabs[path] = g;
        }
        return g;
    }

    /// <summary>Instancia un modelo. scale = factor sobre el tamaño original del modelo.</summary>
    public static GameObject Spawn(string path, Transform parent, Vector3 worldPos, float yaw, float scale, bool outline = false)
    {
        var prefab = Load(path);
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab);
        go.name = path;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        // Conservar la rotación y escala de la raíz del modelo (los FBX de Blender vienen girados -90° en X)
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * prefab.transform.rotation;
        go.transform.localScale = prefab.transform.localScale * scale;
        foreach (var anim in go.GetComponentsInChildren<Animator>()) Object.Destroy(anim);
        linear = path.StartsWith("Quaternius/") || path.StartsWith("Monsters/");
        foliage = path.StartsWith("Quaternius/Nature/");
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = Convert(mats[i], outline);
            r.sharedMaterials = mats;
        }
        linear = false;
        foliage = false;
        FixSkinned(go);
        return go;
    }

    static bool linear, foliage;
    static readonly Dictionary<Material, Material> skinnedMats = new Dictionary<Material, Material>();

    /// <summary>
    /// Las mallas con esqueleto (SkinnedMeshRenderer) no admiten GPU instancing: con él activado los
    /// vértices se dibujan con matrices vacías y el modelo desaparece. Se usan copias sin instancing.
    /// </summary>
    /// <summary>
    /// Escala y apoya en el suelo un modelo animado midiendo su esqueleto ya en pose (las animaciones de
    /// estos FBX cambian la escala de los huesos, así que los límites de la malla en reposo no sirven).
    /// </summary>
    public static void FitSkinned(GameObject go, Animation anim, string clip, float height, Vector3 ground)
    {
        if (anim != null && clip != null && anim[clip] != null)
        {
            anim.Play(clip);
            anim[clip].time = 0f;
            anim.Sample();
        }
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (smrs.Length == 0) return;
        // Medir la malla ya deformada por el esqueleto (BakeMesh), que es lo que realmente se ve
        System.Func<Bounds> measure = () =>
        {
            bool any = false;
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            var baked = new Mesh();
            foreach (var smr in smrs)
            {
                if (smr.sharedMesh == null) continue;
                smr.BakeMesh(baked, true);
                var m = smr.transform.localToWorldMatrix;
                var vs = baked.vertices;
                for (int i = 0; i < vs.Length; i += 2)
                {
                    Vector3 w = m.MultiplyPoint3x4(vs[i]);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; }
                    else b.Encapsulate(w);
                }
            }
            Object.Destroy(baked);
            return b;
        };
        var bb = measure();
        if (bb.size.y < 0.0001f) return;
        go.transform.localScale *= height / bb.size.y;
        bb = measure();
        go.transform.position += new Vector3(ground.x - bb.center.x, ground.y - bb.min.y, ground.z - bb.center.z);
        foreach (var smr in smrs)
        {
            smr.updateWhenOffscreen = false;
            smr.localBounds = new Bounds(smr.localBounds.center, smr.localBounds.size * 2f);
        }
    }

    public static void FixSkinned(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].enableInstancing) continue;
                Material m;
                if (!skinnedMats.TryGetValue(mats[i], out m))
                {
                    m = new Material(mats[i]) { enableInstancing = false };
                    skinnedMats[mats[i]] = m;
                }
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }
    /// <summary>Si se asigna, permite recolorear materiales por nombre (p. ej. el tejado de cada región).</summary>
    public static System.Func<string, Color, Color> Recolor;
    static readonly Dictionary<string, Material> recolored = new Dictionary<string, Material>();

    static Material Convert(Material src, bool outline)
    {
        if (src == null) return Mat.Toon(Color.white);
        Material m;
        if (!outline && Recolor == null && converted.TryGetValue(src, out m)) return m;
        Color c = src.HasProperty("_Color") ? src.color : Color.white;
        // Los modelos de Quaternius guardan el color en espacio lineal: pasarlo a gamma para que no se vean oscuros.
        if (linear) c = new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b)) * 1.08f;
        c.a = 1f;
        string recolorKey = null;
        if (Recolor != null)
        {
            Color before = c;
            c = Recolor(src.name, c);
            c.a = 1f;
            if (c == before && converted.TryGetValue(src, out m) && !outline) return m;
            recolorKey = src.name + "_" + src.GetHashCode() + "_" + ColorUtility.ToHtmlStringRGB(c);
            if (!outline && recolored.TryGetValue(recolorKey, out m)) return m;
        }
        // Paleta más natural (verdes cálidos en vez de turquesa) para un aspecto de mundo de fantasía
        switch (src.name)
        {
            case "leafsGreen": c = new Color(0.42f, 0.76f, 0.3f); break;
            case "leafsDark": c = new Color(0.2f, 0.52f, 0.3f); break;
            case "grass": c = new Color(0.47f, 0.8f, 0.34f); break;
            case "stone": c = new Color(0.74f, 0.75f, 0.8f); break;
            case "woodBark": c = new Color(0.62f, 0.4f, 0.26f); break;
            case "woodBarkDark": c = new Color(0.45f, 0.3f, 0.22f); break;
            case "dirt": c = new Color(0.62f, 0.5f, 0.42f); break;
        }
        Texture tex = src.HasProperty("_MainTex") ? src.mainTexture : null;
        string n = src.name.ToLowerInvariant();
        float wind = n.Contains("leaf") ? 0.9f : 0f;
        // Árboles de Quaternius: todo lo que no es tronco ni roca se mece con el viento
        if (foliage && !(n.Contains("wood") || n.Contains("trunk") || n.Contains("bark") || n.Contains("rock") || n.Contains("stone") || n.Contains("brown"))) wind = 0.8f;
        if (n.Contains("water")) return Mat.Toon(new Color(0.45f, 0.8f, 1f), 0, new Color(0.1f, 0.25f, 0.35f));
        m = outline ? Mat.Character(c, 0.012f) : Mat.Toon(c, wind);
        if (tex != null)
        {
            m = new Material(m);
            m.mainTexture = tex;
            m.enableInstancing = true;
        }
        if (!outline && recolorKey != null) recolored[recolorKey] = m;
        else if (!outline) converted[src] = m;
        return m;
    }

    /// <summary>Añade una caja de colisión que envuelve el modelo.</summary>
    public static void Solid(GameObject go, float shrink = 0.9f)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        var col = go.AddComponent<BoxCollider>();
        Vector3 s = go.transform.lossyScale;
        col.center = go.transform.InverseTransformPoint(b.center);
        Vector3 size = Quaternion.Inverse(go.transform.rotation) * b.size;
        col.size = new Vector3(Mathf.Abs(size.x) / s.x, Mathf.Abs(size.y) / s.y, Mathf.Abs(size.z) / s.z) * shrink;
    }

    /// <summary>Personaje de bloques (Blocky Characters) con sus huesos para animarlo.</summary>
    public class Rig
    {
        public Transform root, legL, legR, armL, armR, head, torso;
        public Animation anim;
        public string idleClip, walkClip, waveClip;

        void PlayClip(string clip, float speed = 1f)
        {
            if (clip == null) return;
            var st = anim[clip];
            if (st != null) st.speed = speed;
            if (!anim.IsPlaying(clip)) anim.CrossFade(clip, 0.25f);
        }

        public void Walk(float phase, float amount)
        {
            if (anim != null) { PlayClip(amount > 0.05f ? walkClip : idleClip); return; }
            float s = Mathf.Sin(phase) * 35f * amount;
            if (legL != null) legL.localRotation = Quaternion.Euler(s, 0, 0);
            if (legR != null) legR.localRotation = Quaternion.Euler(-s, 0, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(-s * 0.8f, 0, 0);
            if (armR != null) armR.localRotation = Quaternion.Euler(s * 0.8f, 0, 0);
        }

        public void Idle(float t)
        {
            if (anim != null) { PlayClip(idleClip); return; }
            if (head != null) head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 4f, Mathf.Sin(t * 0.5f) * 15f, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, 0, 0);
            if (armR != null) armR.localRotation = Quaternion.Euler(-Mathf.Sin(t * 1.3f) * 4f, 0, 0);
            if (legL != null) legL.localRotation = Quaternion.identity;
            if (legR != null) legR.localRotation = Quaternion.identity;
        }

        public void Wave(float t)
        {
            if (anim != null) { PlayClip(waveClip != null ? waveClip : idleClip); return; }
            if (armR != null) armR.localRotation = Quaternion.Euler(0, 0, 150f + Mathf.Sin(t * 8f) * 20f);
        }
    }

    // ------------------------------------------------------------------ Personajes animados (Quaternius, CC0)

    public static readonly string[] Villagers =
    {
        "Casual_Male", "Casual_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female",
        "Worker_Male", "Worker_Female", "OldClassy_Male", "OldClassy_Female", "Chef_Female", "Cowboy_Female",
        "Doctor_Male_Old", "Kimono_Female", "Wizard", "Witch", "Elf", "Knight_Golden_Female"
    };

    public static bool IsFemale(string model) { return model.Contains("Female") || model == "Witch" || model == "Elf" || model.Contains("feminine"); }

    static readonly string[] SkinsFeminine = { "skin-adventurer", "skin-skater-feminine", "skin-cyborg-feminine", "skin-human-feminine", "skin-survivor-feminine" };
    static readonly string[] SkinsMasculine = { "skin-skater-masculine", "skin-criminal-masculine", "skin-human-masculine", "skin-survivor-masculine" };
    static AnimationClip idleClipK, walkClipK;

    static AnimationClip FirstClip(string path)
    {
        foreach (var c in Resources.LoadAll<AnimationClip>(path))
            if (!c.name.StartsWith("__preview")) return c;
        return null;
    }

    /// <summary>Aldeano con piel texturizada (Kenney Animated Characters, CC0) y animaciones de reposo y caminar.</summary>
    public static Rig Textured(Transform parent, int seed, float height)
    {
        bool female = (seed & 1) == 0;
        var go = Spawn("KenneyChars/" + (female ? "character-feminine" : "character-medium"), parent, parent.position, parent.eulerAngles.y, 1f, true);
        if (go == null) return null;
        var skins = female ? SkinsFeminine : SkinsMasculine;
        var tex = Resources.Load<Texture2D>("KenneyChars/" + skins[Mathf.Abs(seed / 2) % skins.Length]);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var m = new Material(Mat.Character(Color.white, 0.01f));
            if (tex != null) m.mainTexture = tex;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            r.sharedMaterials = mats;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = false;
        }
        var b = WorldBounds(go);
        if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
        Settle(go, parent.position);
        go.name = female ? "Aldeana feminine" : "Aldeano";
        FixSkinned(go);
        var rig = new Rig { root = go.transform, anim = go.GetComponentInChildren<Animation>() };
        if (rig.anim == null) rig.anim = go.AddComponent<Animation>();
        if (idleClipK == null) idleClipK = FirstClip("KenneyChars/idle");
        if (walkClipK == null) walkClipK = FirstClip("KenneyChars/walk");
        if (idleClipK != null) { rig.anim.AddClip(idleClipK, "idle"); rig.idleClip = "idle"; rig.anim["idle"].wrapMode = WrapMode.Loop; }
        if (walkClipK != null) { rig.anim.AddClip(walkClipK, "walk"); rig.walkClip = "walk"; rig.anim["walk"].wrapMode = WrapMode.Loop; }
        rig.anim.cullingType = AnimationCullingType.BasedOnRenderers;
        FitSkinned(go, rig.anim, rig.idleClip, height, parent.position);
        if (rig.idleClip != null) { rig.anim.Play(rig.idleClip); rig.anim[rig.idleClip].time = Random.value * 2f; }
        return rig;
    }

    /// <summary>Personaje animado de Quaternius, escalado a la altura indicada, con piel y ropa recoloreadas.</summary>
    public static Rig Character(Transform parent, string model, float height, Color skin, Color? clothes)
    {
        // Piel y ropa se recolorean durante la conversión (por el nombre original del material)
        Recolor = (n, c) =>
        {
            string l = n.ToLowerInvariant();
            if (l.StartsWith("skin")) return skin;
            if (clothes.HasValue && (l.StartsWith("shirt") || l.StartsWith("clothes"))) return Color.Lerp(c, clothes.Value, 0.7f);
            return c;
        };
        var go = Spawn("Quaternius/People/" + model, parent, parent.position, parent.eulerAngles.y, 1f, true);
        Recolor = null;
        if (go == null) return null;
        var b = WorldBounds(go);
        if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
        Settle(go, parent.position);

        FixSkinned(go);
        var rig = new Rig { root = go.transform, anim = go.GetComponentInChildren<Animation>() };
        if (rig.anim != null)
        {
            rig.anim.cullingType = AnimationCullingType.BasedOnRenderers;
            foreach (AnimationState s in rig.anim)
            {
                string n = s.name.ToLowerInvariant();
                if (n.EndsWith("|idle")) rig.idleClip = s.name;
                else if (n.EndsWith("|walk")) rig.walkClip = s.name;
                else if (n.EndsWith("|victory")) rig.waveClip = s.name;
            }
            if (rig.waveClip != null) rig.anim[rig.waveClip].wrapMode = WrapMode.Loop;
            FitSkinned(go, rig.anim, rig.idleClip, height, parent.position);
            if (rig.idleClip != null) { rig.anim.Play(rig.idleClip); rig.anim[rig.idleClip].time = Random.value * 2f; }
        }
        return rig;
    }

    public static readonly string[] People = { "a", "b", "c", "d", "e", "f", "g", "h", "i", "k", "l", "m", "n", "o", "p", "q", "r" };

    public static Rig Person(Transform parent, int index, float height = 2.3f)
    {
        var go = Spawn("People/character-" + People[Mathf.Abs(index) % People.Length], parent, parent.position, parent.eulerAngles.y, height / 2.7f, true);
        if (go == null) return null;
        var rig = new Rig { root = go.transform };
        foreach (var t in go.GetComponentsInChildren<Transform>())
        {
            switch (t.name)
            {
                case "leg-left": rig.legL = t; break;
                case "leg-right": rig.legR = t; break;
                case "arm-left": rig.armL = t; break;
                case "arm-right": rig.armR = t; break;
                case "head": rig.head = t; break;
                case "torso": rig.torso = t; break;
            }
        }
        return rig;
    }

    // ------------------------------------------------------------------ Ajuste automático de piezas

    public static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>Coloca un modelo de modo que su base quede en el suelo y su centro sobre (x, z).</summary>
    public static void Settle(GameObject go, Vector3 center)
    {
        var b = WorldBounds(go);
        go.transform.position += new Vector3(center.x - b.center.x, center.y - b.min.y, center.z - b.center.z);
    }

    /// <summary>Tramo de muralla de a a b: estira el modelo a lo largo y le da la altura indicada.</summary>
    public static GameObject Span(string path, Transform parent, Vector3 a, Vector3 b, float height, float thickness)
    {
        var go = Spawn(path, parent, a, 0, 1f);
        if (go == null) return null;
        var size = WorldBounds(go).size;
        Vector3 d = b - a;
        d.y = 0;
        bool alongX = size.x >= size.z;
        float yaw = alongX ? Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float along = d.magnitude / Mathf.Max(0.01f, alongX ? size.x : size.z);
        float across = thickness / Mathf.Max(0.01f, alongX ? size.z : size.x);
        float up = height / Mathf.Max(0.01f, size.y);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = alongX ? new Vector3(along, up, across) : new Vector3(across, up, along);
        Vector3 mid = (a + b) / 2f;
        mid.y = Mathf.Min(a.y, b.y) - 0.3f;
        Settle(go, mid);
        return go;
    }

    /// <summary>Torre apilando piezas (base, cuerpo y tejado) del Castle Kit.</summary>
    public static Transform Tower(Transform parent, Vector3 pos, float width, string[] pieces)
    {
        var root = new GameObject("Torre").transform;
        root.SetParent(parent, false);
        root.position = pos;
        float y = pos.y - 0.3f;
        foreach (var p in pieces)
        {
            var go = Spawn(p, root, pos, 0, 1f);
            if (go == null) continue;
            var size = WorldBounds(go).size;
            float s = width / Mathf.Max(0.01f, Mathf.Max(size.x, size.z));
            go.transform.localScale = Vector3.one * s;
            Settle(go, new Vector3(pos.x, y, pos.z));
            y = WorldBounds(go).max.y - 0.05f;
        }
        var col = root.gameObject.AddComponent<CapsuleCollider>();
        col.radius = width * 0.45f;
        col.height = y - pos.y;
        col.center = new Vector3(0, (y - pos.y) / 2f, 0);
        return root;
    }

    // ------------------------------------------------------------------ Casas modulares

    /// <summary>
    /// Casa de w x d módulos (Fantasy Town Kit): paredes con puerta y ventanas y tejado en punta.
    /// </summary>
    public static void House(Transform parent, Vector3 pos, float yaw, int w, int d, bool wood, float scale)
    {
        var root = new GameObject("Casa").transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0, yaw, 0);
        root.localScale = Vector3.one * scale;
        string prefix = wood ? "Town/wall-wood" : "Town/wall";
        for (int floor = 0; floor < 2; floor++)
        {
            float y = floor;
            for (int i = 0; i < w; i++)
                for (int j = 0; j < d; j++)
                {
                    Vector3 cell = new Vector3(i - (w - 1) / 2f, y, j - (d - 1) / 2f);
                    if (i == 0) Piece(root, Pick(prefix, floor, i + j), cell, 0);
                    if (i == w - 1) Piece(root, Pick(prefix, floor, i + j + 1), cell, 180);
                    if (j == d - 1) Piece(root, Pick(prefix, floor, i + j + 2), cell, 90);
                    if (j == 0)
                    {
                        bool door = floor == 0 && i == w / 2;
                        Piece(root, door ? prefix + "-door" : Pick(prefix, floor, i + j + 3), cell, 270);
                    }
                }
        }
        var roof = Spawn(w >= 3 ? "Town/roof-high-point" : "Town/roof-point", root, Vector3.zero, 0, 1f);
        if (roof != null)
        {
            roof.transform.localPosition = new Vector3(0, 2f, 0);
            roof.transform.localScale = new Vector3(w / 1.1f * 1.04f, Mathf.Max(w, d) * 0.55f, d / 1.1f * 1.04f);
        }
        var chimney = Spawn("Town/chimney", root, Vector3.zero, 0, 1f);
        if (chimney != null) chimney.transform.localPosition = new Vector3(w * 0.25f, 2f, d * 0.2f);
        var col = root.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 1f, 0);
        col.size = new Vector3(w, 2f, d);
    }

    static string Pick(string prefix, int floor, int k)
    {
        if (floor == 1) return k % 2 == 0 ? prefix + "-window-small" : prefix;
        return k % 3 == 0 ? prefix : prefix + "-window-shutters";
    }

    static void Piece(Transform root, string path, Vector3 localPos, float yaw)
    {
        var p = Spawn(path, root, Vector3.zero, 0, 1f);
        if (p == null) return;
        p.transform.localPosition = localPos;
        p.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        p.transform.localScale = Vector3.one;
    }
}
