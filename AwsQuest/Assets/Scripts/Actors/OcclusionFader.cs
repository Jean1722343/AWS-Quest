using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cuando un árbol, una casa o un muro queda entre la cámara y Cody, se vuelve transparente poco a poco
/// (tramado en el shader) y recupera su aspecto al dejar de estorbar, como en los RPG de acción.
/// </summary>
public class OcclusionFader : MonoBehaviour
{
    class Entry { public Renderer[] renderers; public float fade, target; }

    static readonly int FadeId = Shader.PropertyToID("_Fade");
    const float MaxFade = 0.78f;
    readonly Dictionary<Transform, Entry> entries = new Dictionary<Transform, Entry>();
    readonly List<Transform> done = new List<Transform>();
    readonly RaycastHit[] hits = new RaycastHit[24];
    readonly Collider[] near = new Collider[16];
    MaterialPropertyBlock block;

    void LateUpdate()
    {
        if (block == null) block = new MaterialPropertyBlock();
        foreach (var e in entries.Values) e.target = 0f;

        var player = Player.I;
        var game = Game.I;
        if (player != null && game != null && !game.CinematicActive && !Interior.Inside && (game.cam == null || !game.cam.titleMode))
        {
            Vector3 from = transform.position;
            Vector3 to = player.transform.position + Vector3.up * 1.3f;
            Vector3 d = to - from;
            float dist = d.magnitude - 1.2f;
            if (dist > 0.5f)
            {
                int n = Physics.SphereCastNonAlloc(from, 0.7f, d.normalized, hits, dist, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var c = hits[i].collider;
                    if (c == null || c is MeshCollider) continue;                                   // el terreno no se disuelve
                    if (c.GetComponentInParent<Unit>() != null || c.GetComponentInParent<Player>() != null) continue;
                    if (c.GetComponentInParent<Interactable>() != null) continue;                    // cofres, personajes, pergaminos
                    Transform root = c.transform;
                    Entry e;
                    if (!entries.TryGetValue(root, out e))
                    {
                        var rs = root.GetComponentsInChildren<Renderer>();
                        if (rs.Length == 0 || rs.Length > 40) continue;
                        e = new Entry { renderers = rs };
                        entries[root] = e;
                    }
                    e.target = MaxFade;
                }
            }
            // Pegado a la lente: personajes y objetos a menos de 2,6 m de la cámara no tapan media pantalla
            int m = Physics.OverlapSphereNonAlloc(from, 2.6f, near, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < m; i++)
            {
                var c = near[i];
                if (c == null || c is MeshCollider) continue;
                if (c.GetComponentInParent<Unit>() != null || c.GetComponentInParent<Player>() != null) continue;
                var owner = c.GetComponentInParent<Interactable>();
                Transform root = owner != null ? owner.transform : c.transform;
                Entry e;
                if (!entries.TryGetValue(root, out e))
                {
                    var rs = root.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0 || rs.Length > 60) continue;
                    e = new Entry { renderers = rs };
                    entries[root] = e;
                }
                e.target = 0.9f;
            }
        }

        done.Clear();
        float step = Time.unscaledDeltaTime * 2.6f;
        foreach (var kv in entries)
        {
            var e = kv.Value;
            e.fade = Mathf.MoveTowards(e.fade, e.target, step);
            bool finished = e.fade <= 0f && e.target <= 0f;
            foreach (var r in e.renderers)
            {
                if (r == null) continue;
                if (finished) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(block);
                block.SetFloat(FadeId, e.fade);
                r.SetPropertyBlock(block);
            }
            if (finished || kv.Key == null) done.Add(kv.Key);
        }
        foreach (var t in done) entries.Remove(t);
    }
}
