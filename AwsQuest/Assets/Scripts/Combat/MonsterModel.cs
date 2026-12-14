using UnityEngine;

/// <summary>Monstruos animados descargados (Quaternius, CC0): dragón, esqueleto, murciélago y slime.</summary>
public class MonsterModel : MonoBehaviour
{
    Animation anim;
    string idle, move, attack;

    public static MonsterModel Spawn(string name, Transform parent, float height, Color? tint = null)
    {
        var go = Props.Spawn(name.Contains("/") ? name : "Monsters/" + name, parent, parent.position, parent.eulerAngles.y, 1f, true);
        if (go == null) return null;
        // Escala para alcanzar la altura deseada
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
            Props.Settle(go, parent.position);
        }
        // Monstruos texturizados (Cute Animated Monsters): su textura pintada, con un ligero tinte opcional
        var tex = name.Contains("/") ? Resources.Load<Texture2D>(name + "_Texture") : null;
        if (tex != null)
        {
            var tm = new Material(Mat.Character(Color.white, 0.012f));
            tm.mainTexture = tex;
            tm.enableInstancing = false;
            tm.SetColor("_Color", tint.HasValue ? Color.Lerp(Color.white, tint.Value, 0.45f) : Color.white);
            foreach (var r in rs)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = tm;
                r.sharedMaterials = mats;
            }
        }
        else if (tint.HasValue)
            foreach (var r in rs)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var c = mats[i].GetColor("_Color");
                    if (c.r + c.g + c.b < 2.4f) mats[i] = Mat.Character(Color.Lerp(c, tint.Value, 0.55f), 0.015f);
                }
                r.sharedMaterials = mats;
            }
        Props.FixSkinned(go);
        var m = go.AddComponent<MonsterModel>();
        m.anim = go.GetComponentInChildren<Animation>();
        if (m.anim != null)
        {
            foreach (AnimationState s in m.anim)
            {
                string n = s.name.ToLowerInvariant();
                if (m.idle == null && (n.Contains("idle") || n.Contains("fly"))) m.idle = s.name;
                if (m.move == null && !n.Contains("carry") && (n.Contains("walk") || n.Contains("run") || n.Contains("fly"))) m.move = s.name;
                if (m.attack == null && (n.Contains("attack") || n.Contains("punch") || n.Contains("bite") || n.Contains("headbutt"))) m.attack = s.name;
                if (n.Contains("pickup") || n.Contains("sitdown") || n.Contains("defeat") || n.Contains("carry")) continue;
            }
            if (m.idle == null) foreach (AnimationState s in m.anim) { m.idle = s.name; break; }
            if (m.move == null) m.move = m.idle;
            Props.FitSkinned(go, m.anim, m.idle, height, parent.position);
            if (m.idle != null) m.anim.Play(m.idle);
        }
        return m;
    }

    public void Moving(bool moving)
    {
        if (anim == null) return;
        string clip = moving ? move : idle;
        if (clip != null && !anim.IsPlaying(clip) && (attack == null || !anim.IsPlaying(attack))) anim.CrossFade(clip, 0.2f);
    }

    /// <summary>Reproduce una vez el clip cuyo nombre contenga el texto (por ejemplo «victory») y vuelve al reposo.</summary>
    public void Emote(string key)
    {
        if (anim == null) return;
        foreach (AnimationState s in anim)
            if (s.name.ToLowerInvariant().Contains(key))
            {
                anim.CrossFade(s.name, 0.15f);
                if (idle != null) anim.CrossFadeQueued(idle, 0.25f);
                return;
            }
    }

    public void Attack()
    {
        if (anim != null && attack != null) { anim.CrossFade(attack, 0.1f); anim.CrossFadeQueued(idle, 0.2f); }
    }
}
