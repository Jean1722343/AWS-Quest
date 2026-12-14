using System.Collections.Generic;
using UnityEngine;

/// <summary>Base de todo lo que se puede golpear: enemigos y jefes.</summary>
public abstract class Unit : MonoBehaviour
{
    public static readonly List<Unit> All = new List<Unit>();
    /// <summary>Verdadero mientras un proyectil del jugador aplica su golpe (para el Bucket de prácticas).</summary>
    public static bool ProjectileHit;

    public string displayName;
    public int level = 1;
    public float maxHp = 50f, hp = 50f, radius = 1f, damage = 8f;
    public bool isBoss;

    protected Renderer[] rends;
    protected MaterialPropertyBlock block;
    protected float flash, hitStun;
    protected Vector3 knock;

    public bool Alive { get { return hp > 0f; } }
    public virtual Vector3 Center { get { return transform.position + Vector3.up * radius; } }

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    protected void CacheRenderers()
    {
        rends = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    /// <summary>Congela al enemigo un instante (arma Mandoble Glacier).</summary>
    public float frozen;
    public void Freeze(float t)
    {
        frozen = Mathf.Max(frozen, t);
        VFX.Burst(Center, new Color(0.7f, 0.9f, 1f), 10, 3f, 0.3f, 0.5f);
    }

    /// <summary>Solo se le puede golpear buceando (enemigos del fondo del lago).</summary>
    public bool requiresDive;
    float diveHintT;

    public void Hit(float amount, Vector3 from, float knockback, bool crit = false)
    {
        if (!Alive) return;
        if (requiresDive && Player.I != null && !Player.I.diving)
        {
            if (Time.time > diveHintT) { diveHintT = Time.time + 1.5f; VFX.Number(Center + Vector3.up * 2f, "¡Bucea para alcanzarlo!", new Color(0.6f, 0.9f, 1f), 0.1f); }
            return;
        }
        amount = Mathf.Round(amount);
        hp -= amount;
        flash = 1f;
        Vector3 dir = transform.position - from;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f && !isBoss) knock = dir.normalized * knockback;
        hitStun = isBoss ? 0f : 0.25f;
        VFX.Number(Center + Vector3.up * (radius + 0.4f), crit ? amount + "!" : amount.ToString(),
                   crit ? new Color(1f, 0.85f, 0.2f) : Color.white, crit ? 0.16f : 0.12f);
        VFX.Burst(Center, new Color(1f, 0.95f, 0.7f), 8, 5f, 0.35f, 0.35f);
        OnHit(amount);
        if (hp <= 0f)
        {
            hp = 0f;
            Die();
        }
    }

    protected virtual void OnHit(float amount) { }
    protected abstract void Die();

    protected void UpdateFlash()
    {
        if (flash <= 0f || rends == null) return;
        flash = Mathf.Max(0f, flash - Time.deltaTime * 7f);
        Mat.SetFlash(rends, block, flash);
    }

    /// <summary>¿Hay un obstáculo sólido (casa, árbol, muro...) en esa posición? Ignora terreno, disparadores y otros personajes.</summary>
    public bool Obstructed(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * (r + 0.3f), r, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is MeshCollider || c is CharacterController) continue;
            if (c.transform.IsChildOf(transform) || c.GetComponentInParent<Unit>() != null) continue;
            return true;
        }
        return false;
    }

    protected void AddBodyCollider(float r, float h)
    {
        var col = gameObject.AddComponent<CapsuleCollider>();
        col.radius = r;
        col.height = h;
        col.center = new Vector3(0, h / 2f, 0);
    }

    /// <summary>Enemigo vivo más cercano a un punto.</summary>
    public static Unit Nearest(Vector3 p, float range, Unit except = null)
    {
        Unit best = null;
        float bestD = range;
        foreach (var u in All)
        {
            if (!u.Alive || u == except) continue;
            float d = Vector3.Distance(p, u.transform.position) - u.radius;
            if (d < bestD) { bestD = d; best = u; }
        }
        return best;
    }
}
