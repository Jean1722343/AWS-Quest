using UnityEngine;

/// <summary>Proyectil de Cody (objetos S3) o de los enemigos.</summary>
public class Projectile : MonoBehaviour
{
    public bool fromPlayer;
    public float damage, speed = 25f, life = 2.5f, hitRadius = 0.8f;
    public Vector3 direction;
    public Color color;
    public float gravity;
    public System.Action<Vector3> onImpact;
    Vector3 velocity;

    public static Projectile Spawn(Vector3 pos, Vector3 dir, float speed, float damage, bool fromPlayer, Color color, float size = 0.5f, string shape = "orb")
    {
        var go = new GameObject(fromPlayer ? "Disparo" : "Proyectil enemigo");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(dir);
        if (shape == "cube")
        {
            Geo.Box(go.transform, Vector3.zero, Vector3.one * size, Mat.Toon(color, 0, color * 0.6f), new Vector3(45, 45, 0));
            go.transform.GetChild(0).gameObject.AddComponent<Spinner>().speed = new Vector3(400, 300, 0);
        }
        else if (shape == "rock")
        {
            Geo.Ball(go.transform, Vector3.zero, Vector3.one * size, Mat.Toon(color));
        }
        else
        {
            Geo.Ball(go.transform, Vector3.zero, Vector3.one * size, Mat.Toon(Color.white, 0, color));
        }
        VFX.Glow(go.transform, new Color(color.r, color.g, color.b, 0.8f), size * 3.2f);
        VFX.Trail(go, color, size * 0.8f, 0.25f);
        var p = go.AddComponent<Projectile>();
        p.fromPlayer = fromPlayer;
        p.damage = damage;
        p.speed = speed;
        p.direction = dir.normalized;
        p.color = color;
        p.hitRadius = Mathf.Max(0.6f, size);
        return p;
    }

    void Start() { velocity = direction * speed; }

    void Update()
    {
        float dt = Time.deltaTime;
        velocity += Vector3.down * gravity * dt;
        transform.position += velocity * dt;
        life -= dt;
        Vector3 p = transform.position;

        if (fromPlayer)
        {
            foreach (var u in Unit.All)
            {
                if (!u.Alive) continue;
                if (Vector3.Distance(p, u.Center) < u.radius + hitRadius)
                {
                    bool crit = Random.value < 0.15f;
                    Unit.ProjectileHit = true;
                    u.Hit(damage * (crit ? 1.8f : 1f), p - direction, 3f, crit);
                    Unit.ProjectileHit = false;
                    Impact(p);
                    return;
                }
            }
        }
        else
        {
            var pl = Player.I;
            if (pl != null && pl.Alive && Vector3.Distance(p, pl.transform.position + Vector3.up * 1f) < 1.1f + hitRadius * 0.5f)
            {
                pl.Hurt(damage, p - direction);
                Impact(p);
                return;
            }
        }

        if (life <= 0f || p.y < World.Height(p.x, p.z) - 0.2f) Impact(p);
    }

    void Impact(Vector3 p)
    {
        VFX.Burst(p, color, 12, 6f, 0.45f, 0.4f);
        VFX.Flash(p, color, 2f);
        if (onImpact != null) onImpact(p);
        Destroy(gameObject);
    }
}
