using UnityEngine;
using UnityEngine.UI;

/// <summary>Minimapa circular que gira con la cámara y mapa completo del reino.</summary>
public static class MapUI
{
    static Texture2D mapTex;
    const float ViewRadius = 70f;   // metros visibles en el minimapa

    /// <summary>Textura del mapa generada a partir de los colores del terreno.</summary>
    public static Texture2D Texture
    {
        get
        {
            if (mapTex == null) mapTex = World.BuildMapTexture();
            return mapTex;
        }
    }

    // ------------------------------------------------------------------ Niebla de exploración
    const int FogN = 64;
    static Texture2D fogTex;
    static bool[] explored;
    static bool dirty;

    public static Texture2D Fog
    {
        get
        {
            if (fogTex == null)
            {
                fogTex = new Texture2D(FogN, FogN, TextureFormat.RGBA32, false);
                fogTex.wrapMode = TextureWrapMode.Clamp;
                fogTex.filterMode = FilterMode.Bilinear;
                explored = new bool[FogN * FogN];
                Load(Game.I != null ? Game.I.save.fog : "");
            }
            return fogTex;
        }
    }

    static void Load(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            try
            {
                var bytes = System.Convert.FromBase64String(data);
                for (int i = 0; i < explored.Length && i / 8 < bytes.Length; i++) explored[i] = (bytes[i / 8] & (1 << (i % 8))) != 0;
            }
            catch (System.FormatException) { }
        }
        Redraw();
    }

    static void Redraw()
    {
        var px = new Color[FogN * FogN];
        var fogColor = new Color(0.05f, 0.07f, 0.12f, 1f);
        for (int i = 0; i < px.Length; i++) px[i] = explored[i] ? Color.clear : fogColor;
        fogTex.SetPixels(px);
        fogTex.Apply();
        dirty = false;
    }

    /// <summary>Descubre el mapa alrededor de una posición.</summary>
    public static void Reveal(Vector3 world, float radius = 40f)
    {
        var tex = Fog;
        Vector2 uv = ToUV(world);
        float cell = World.Size / FogN;
        int r = Mathf.CeilToInt(radius / cell);
        int cx = Mathf.FloorToInt(uv.x * FogN), cy = Mathf.FloorToInt(uv.y * FogN);
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || y < 0 || x >= FogN || y >= FogN) continue;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                int i = x + y * FogN;
                if (!explored[i]) { explored[i] = true; dirty = true; }
            }
        if (dirty) Redraw();
    }

    public static bool IsExplored(Vector3 world)
    {
        var tex = Fog;
        Vector2 uv = ToUV(world);
        int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * FogN), 0, FogN - 1), y = Mathf.Clamp(Mathf.FloorToInt(uv.y * FogN), 0, FogN - 1);
        return explored[x + y * FogN];
    }

    public static float ExploredPercent()
    {
        var tex = Fog;
        int n = 0;
        foreach (bool b in explored) if (b) n++;
        return 100f * n / explored.Length;
    }

    public static string Serialize()
    {
        if (explored == null) return Game.I != null ? Game.I.save.fog : "";
        var bytes = new byte[explored.Length / 8];
        for (int i = 0; i < explored.Length; i++) if (explored[i]) bytes[i / 8] |= (byte)(1 << (i % 8));
        return System.Convert.ToBase64String(bytes);
    }

    public static void ResetFog() { fogTex = null; explored = null; }

    static void FogOverlay(RectTransform parent)
    {
        var fog = new GameObject("Niebla", typeof(RectTransform)).AddComponent<RawImage>();
        fog.transform.SetParent(parent, false);
        fog.texture = Fog;
        fog.raycastTarget = false;
        UIFactory.Stretch(fog.rectTransform);
    }

    public static Vector2 ToUV(Vector3 world)
    {
        return new Vector2((world.x + World.Size / 2f) / World.Size, (world.z + World.Size / 2f) / World.Size);
    }

    // ------------------------------------------------------------------ Minimapa

    public class Mini : MonoBehaviour
    {
        RectTransform rotator, map, questDot, ring;
        RectTransform[] towerDots;
        float size;

        public static Mini Build(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var frame = UIFactory.Box(parent, "Minimapa", new Color(0.05f, 0.07f, 0.12f, 0.85f));
            frame.sprite = UIFactory.Circle;
            UIFactory.Place(frame.rectTransform, anchor, pos, new Vector2(size + 10, size + 10));
            var maskImg = UIFactory.Box(frame.transform, "Mask", Color.white);
            maskImg.sprite = UIFactory.Circle;
            UIFactory.Place(maskImg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            maskImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            maskImg.raycastTarget = false;

            var m = frame.gameObject.AddComponent<Mini>();
            m.size = size;
            m.rotator = UIFactory.Rect(maskImg.transform, "Rotator");
            UIFactory.Place(m.rotator, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            m.rotator.pivot = new Vector2(0.5f, 0.5f);
            var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(m.rotator, false);
            raw.texture = Texture;
            raw.raycastTarget = false;
            m.map = raw.rectTransform;
            float full = size * World.Size / (ViewRadius * 2f);
            m.map.anchorMin = m.map.anchorMax = new Vector2(0.5f, 0.5f);
            m.map.sizeDelta = new Vector2(full, full);

            FogOverlay(m.map);
            m.towerDots = new RectTransform[Story.Towers.Length];
            for (int i = 0; i < Story.Towers.Length; i++)
            {
                var d = UIFactory.Box(m.map, "Torre", new Color(0.75f, 0.5f, 1f));
                d.sprite = UIFactory.Circle;
                d.raycastTarget = false;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = ToUV(World.Ground(Story.Towers[i]));
                d.rectTransform.sizeDelta = new Vector2(16, 16);
                m.towerDots[i] = d.rectTransform;
            }
            var q = UIFactory.Box(maskImg.transform, "Quest", new Color(1f, 0.8f, 0.2f));
            q.sprite = UIFactory.Circle;
            q.raycastTarget = false;
            q.rectTransform.anchorMin = q.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            q.rectTransform.sizeDelta = new Vector2(22, 22);
            q.gameObject.AddComponent<Outline>().effectColor = Color.black;
            m.questDot = q.rectTransform;

            // Cody en el centro (flecha)
            var arrow = UIFactory.Box(maskImg.transform, "Cody", Cody.Skin);
            arrow.raycastTarget = false;
            UIFactory.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            arrow.gameObject.AddComponent<Outline>().effectColor = Color.white;
            var north = UIFactory.Rect(frame.transform, "N");
            UIFactory.Place(north, new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(40, 34));
            UIFactory.Label(north, "N", 24, TextAnchor.MiddleCenter, Color.white).fontStyle = FontStyle.Bold;
            m.ring = north;
            return m;
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            Vector3 p = g.player.transform.position;
            float full = map.sizeDelta.x;
            Vector2 uv = ToUV(p);
            map.anchoredPosition = new Vector2((0.5f - uv.x) * full, (0.5f - uv.y) * full);
            float yaw = CameraRig.Cam != null ? CameraRig.Cam.transform.eulerAngles.y : 0f;
            rotator.localRotation = Quaternion.Euler(0, 0, yaw);
            // La "N" gira alrededor del borde
            float r = size / 2f + 2f;
            float a = yaw * Mathf.Deg2Rad;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = new Vector2(-Mathf.Sin(a) * r, Mathf.Cos(a) * r) * 0f + new Vector2(Mathf.Sin(-a), Mathf.Cos(-a)) * r;
            for (int i = 0; i < towerDots.Length; i++)
            {
                bool on = (g.save.towers & (1 << i)) != 0;
                towerDots[i].GetComponent<Image>().color = on ? new Color(0.8f, 0.55f, 1f) : new Color(0.5f, 0.5f, 0.55f);
                towerDots[i].gameObject.SetActive(on || IsExplored(World.Ground(Story.Towers[i])));
            }
            // Objetivo de la misión, pegado al borde si está lejos
            Vector3 t = World.Ground(g.Quest.target);
            Vector2 d = new Vector2(t.x - p.x, t.z - p.z) / ViewRadius * (size / 2f);
            d = (Vector2)(Quaternion.Euler(0, 0, yaw) * d);
            if (d.magnitude > size / 2f - 12f) d = d.normalized * (size / 2f - 12f);
            questDot.anchoredPosition = d;
        }
    }

    // ------------------------------------------------------------------ Mapa completo

    public static void BuildFull(RectTransform body)
    {
        var g = Game.I;
        var holder = UIFactory.Rect(body, "Mapa");
        holder.anchorMin = holder.anchorMax = new Vector2(0.35f, 0.5f);
        holder.sizeDelta = new Vector2(640, 640);
        var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
        raw.transform.SetParent(holder, false);
        raw.texture = Texture;
        UIFactory.Stretch(raw.rectTransform);
        raw.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.3f, 0.7f);
        FogOverlay(raw.rectTransform);

        for (int i = 0; i < Story.Regions.Length; i++)
        {
            var reg = Story.Regions[i];
            if (!IsExplored(World.Ground(reg.center))) continue;
            var l = UIFactory.Rect(holder, "Region");
            l.anchorMin = l.anchorMax = ToUV(World.Ground(reg.center));
            l.sizeDelta = new Vector2(240, 40);
            var t = UIFactory.Label(l, reg.name, 22, TextAnchor.MiddleCenter, Color.white);
            t.fontStyle = FontStyle.Bold;
            t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        }
        for (int i = 0; i < Story.Towers.Length; i++)
            if (IsExplored(World.Ground(Story.Towers[i]))) Dot(holder, World.Ground(Story.Towers[i]), (g.save.towers & (1 << i)) != 0 ? new Color(0.8f, 0.55f, 1f) : new Color(0.45f, 0.45f, 0.5f), 18);
        for (int i = 0; i < Story.Bosses.Length; i++)
            if ((g.save.bosses & (1 << i)) == 0 && IsExplored(World.Ground(Story.Bosses[i].arena))) Dot(holder, World.Ground(Story.Bosses[i].arena), new Color(0.9f, 0.15f, 0.2f), 22);
        foreach (var d in Story.Dungeons) if (IsExplored(World.Ground(d.pos))) Dot(holder, World.Ground(d.pos), d.color, 18);
        Dot(holder, World.Ground(g.Quest.target), new Color(1f, 0.8f, 0.2f), 24);
        Dot(holder, g.player.transform.position, Cody.Skin, 26);

        var legend = UIFactory.Rect(body, "Leyenda");
        UIFactory.SetAnchors(legend, 0.66f, 0.05f, 0.99f, 0.95f);
        var txt = UIFactory.Label(legend,
            "Verde: Cody\nDorado: objetivo de la misión\nMorado: torres Route 53 (gris = sin descubrir)\nRojo: jefes por derrotar\nAzul y rojo claro: mazmorras\n\n" +
            "Mapa explorado: " + Mathf.RoundToInt(ExploredPercent()) + " %\nLas zonas oscuras se descubren al explorarlas.\n\nCofres abiertos: " + g.save.chests.Count + "/" + World.ChestSpots.Count + "\nJefes derrotados: " + g.save.Count(g.save.bosses) + "/6",
            26, TextAnchor.UpperLeft, Color.white);
        txt.lineSpacing = 1.2f;
    }

    static void Dot(RectTransform parent, Vector3 world, Color c, float size)
    {
        var d = UIFactory.Box(parent, "Dot", c);
        d.sprite = UIFactory.Circle;
        d.raycastTarget = false;
        d.rectTransform.anchorMin = d.rectTransform.anchorMax = ToUV(world);
        d.rectTransform.sizeDelta = new Vector2(size, size);
        d.gameObject.AddComponent<Outline>().effectColor = Color.black;
    }
}
