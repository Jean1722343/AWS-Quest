using UnityEngine;

/// <summary>
/// Cody, el cocodrilo: modelo 3D hecho de piezas y animación procedural
/// (caminar, combos, esquivar, hechizos, golpes y 6 emotes).
/// </summary>
public class Cody : MonoBehaviour
{
    public enum State { Normal, Attack, Dodge, Cast, Hurt, Down, Emote }

    public static readonly string[] EmoteNames = { "Hola", "Sígueme", "Baile del Deploy", "¡Idea!", "Celebrar", "Floss en la nube" };

    public static readonly Color Skin = new Color(0.37f, 0.74f, 0.6f);
    public static readonly Color DarkSkin = new Color(0.2f, 0.5f, 0.42f);
    public static readonly Color Belly = new Color(0.99f, 0.81f, 0.3f);
    public static readonly Color Stripe = new Color(0.86f, 0.6f, 0.2f);

    // Pivotes
    Transform model, body, head, jaw, armL, armR, legL, legR, eyeLidL, eyeLidR, bulb, accessory;
    readonly Transform[] tail = new Transform[4];
    Renderer[] renderers;
    MaterialPropertyBlock block;

    public State state { get; private set; }
    float stateTime, stateLength;
    int attackIndex, emote;
    float move;          // 0..1
    float walkPhase;
    float flash;
    float blinkTimer = 3f;

    public bool Busy { get { return state == State.Attack || state == State.Dodge || state == State.Cast || state == State.Down; } }
    public int CurrentEmote { get { return state == State.Emote ? emote : -1; } }
    public int AnimCode { get { return (int)state; } }

    /// <summary>Construye a Cody. accent = color del pañuelo (distingue a los jugadores en multijugador).</summary>
    public static Cody Build(Transform root, Color accent, bool showAccessory = true)
    {
        var c = root.gameObject.AddComponent<Cody>();
        c.Construct(accent, showAccessory);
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

        // Cuerpo en forma de pera, panza amarilla con rayas y manchas oscuras.
        Geo.Ball(body, new Vector3(0, 0.45f, 0), new Vector3(1.35f, 1.3f, 1.15f), skin);
        Geo.Ball(body, new Vector3(0, 1.05f, 0.05f), new Vector3(1.05f, 0.95f, 0.95f), skin);
        Geo.Ball(body, new Vector3(0, 0.45f, 0.24f), new Vector3(1.05f, 1.1f, 0.8f), belly);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.1f + i * 0.2f;
            float w = 0.85f - Mathf.Abs(i - 1.5f) * 0.12f;
            Geo.Box(body, new Vector3(0, y, 0.6f - Mathf.Abs(i - 1.5f) * 0.03f), new Vector3(w, 0.04f, 0.12f), stripe, new Vector3(-8 + i * 6, 0, 0));
        }
        Geo.Ball(body, new Vector3(0.52f, 0.55f, -0.25f), new Vector3(0.2f, 0.14f, 0.08f), dark, new Vector3(0, 60, 0));
        Geo.Ball(body, new Vector3(-0.5f, 0.75f, -0.3f), new Vector3(0.16f, 0.12f, 0.07f), dark, new Vector3(0, -60, 0));
        Geo.Ball(body, new Vector3(0.38f, 1.15f, -0.35f), new Vector3(0.14f, 0.1f, 0.06f), dark, new Vector3(0, 40, 0));

        // Púas en la espalda
        for (int i = 0; i < 5; i++)
        {
            float y = 1.35f - i * 0.28f;
            float z = -0.35f - i * 0.06f;
            Geo.ConeObj(body, new Vector3(0, y, z), new Vector3(0.2f, 0.32f, 0.2f), dark, new Vector3(-110 + i * 6, 0, 0));
        }

        // Cabeza: cráneo redondo, hocico largo, mandíbula articulada, ojos grandes con párpados.
        head = Geo.Pivot(body, "Head", new Vector3(0, 1.45f, 0.08f));
        Geo.Ball(head, new Vector3(0, 0.12f, 0), new Vector3(0.95f, 0.75f, 0.9f), skin);
        Geo.Ball(head, new Vector3(0, 0.08f, 0.62f), new Vector3(0.78f, 0.42f, 1.25f), skin);
        Geo.Ball(head, new Vector3(0, 0.22f, 1.12f), new Vector3(0.5f, 0.24f, 0.36f), skin);
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Ball(head, new Vector3(s * 0.13f, 0.3f, 1.16f), new Vector3(0.16f, 0.14f, 0.16f), skin);
            Geo.Ball(head, new Vector3(s * 0.13f, 0.36f, 1.2f), new Vector3(0.06f, 0.04f, 0.06f), black);
        }
        // Dientes del maxilar superior (sonrisa pícara)
        for (int i = 0; i < 5; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float z = 0.45f + i * 0.17f;
                Geo.ConeObj(head, new Vector3(s * (0.33f - i * 0.03f), -0.08f, z), new Vector3(0.1f, 0.14f, 0.1f), tooth, new Vector3(180, 0, 0));
            }
        jaw = Geo.Pivot(head, "Jaw", new Vector3(0, -0.1f, 0.15f));
        Geo.Ball(jaw, new Vector3(0, -0.05f, 0.45f), new Vector3(0.72f, 0.26f, 1.05f), skin);
        Geo.Ball(jaw, new Vector3(0, 0.02f, 0.42f), new Vector3(0.6f, 0.14f, 0.9f), belly);

        for (int s = -1; s <= 1; s += 2)
        {
            var eye = Geo.Pivot(head, s < 0 ? "EyeL" : "EyeR", new Vector3(s * 0.24f, 0.48f, 0.18f));
            Geo.Ball(eye, Vector3.zero, new Vector3(0.42f, 0.46f, 0.38f), white);
            Geo.Ball(eye, new Vector3(-s * 0.02f, -0.02f, 0.17f), new Vector3(0.18f, 0.2f, 0.08f), black);
            Geo.Ball(eye, new Vector3(-s * 0.05f, 0.04f, 0.2f), new Vector3(0.05f, 0.05f, 0.02f), white);
            var lid = Geo.Pivot(eye, "Lid", Vector3.zero);
            Geo.Ball(lid, new Vector3(0, 0.1f, 0.02f), new Vector3(0.46f, 0.3f, 0.42f), skin);
            Geo.Box(lid, new Vector3(0, 0.25f, 0.06f), new Vector3(0.36f, 0.06f, 0.2f), dark, new Vector3(0, 0, s * 12));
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
            Geo.Caps(arm, new Vector3(s * 0.1f, -0.72f, 0.1f), new Vector3(0.08f, 0.1f, 0.08f), dark);
        }

        // Piernas cortas y pies
        legL = Geo.Pivot(model, "LegL", new Vector3(-0.35f, 0.55f, 0));
        legR = Geo.Pivot(model, "LegR", new Vector3(0.35f, 0.55f, 0));
        foreach (var leg in new[] { legL, legR })
        {
            Geo.Caps(leg, new Vector3(0, -0.25f, 0), new Vector3(0.32f, 0.28f, 0.32f), skin);
            Geo.Ball(leg, new Vector3(0, -0.5f, 0.12f), new Vector3(0.34f, 0.16f, 0.5f), dark);
        }

        // Cola articulada con púas
        Transform parent = body;
        Vector3 offset = new Vector3(0, 0.2f, -0.55f);
        for (int i = 0; i < 4; i++)
        {
            tail[i] = Geo.Pivot(parent, "Tail" + i, offset);
            float s = 0.62f - i * 0.12f;
            Geo.Ball(tail[i], new Vector3(0, -0.02f, -0.22f), new Vector3(s, s * 0.8f, s * 1.3f), skin);
            Geo.ConeObj(tail[i], new Vector3(0, s * 0.3f, -0.2f), new Vector3(0.14f, 0.24f, 0.14f), dark, new Vector3(-120, 0, 0));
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
    }

    // ------------------------------------------------------------------ Órdenes de animación

    public void SetMove(float speed01) { move = Mathf.Clamp01(speed01); }

    void Enter(State s, float length)
    {
        state = s;
        stateTime = 0f;
        stateLength = length;
        bulb.gameObject.SetActive(false);
    }

    public void PlayAttack(int index) { attackIndex = index; Enter(State.Attack, index == 2 ? 0.5f : 0.34f); }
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
        float dt = Time.deltaTime;
        stateTime += dt;
        if (state != State.Normal && state != State.Down && stateTime >= stateLength) Enter(State.Normal, 0f);

        walkPhase += dt * Mathf.Lerp(0f, 13f, move);
        float t = Time.time;
        float s = Mathf.Sin(walkPhase);
        float bounce = Mathf.Abs(Mathf.Sin(walkPhase)) * move;

        // Valores por defecto (reposo + caminar)
        Vector3 modelPos = new Vector3(0, bounce * 0.15f, 0);
        Vector3 modelRot = Vector3.zero;
        Vector3 bodyRot = new Vector3(move * 10f, 0, s * 4f * move);
        Vector3 bodyScale = new Vector3(1f, 1f + Mathf.Sin(t * 2.2f) * 0.015f, 1f);
        Vector3 headRot = new Vector3(-move * 6f, Mathf.Sin(t * 0.7f) * 6f * (1 - move), 0);
        float jawOpen = 0f;
        Vector3 armLRot = new Vector3(-s * 45f * move, 0, -8f);
        Vector3 armRRot = new Vector3(s * 45f * move, 0, 8f);
        Vector3 legLRot = new Vector3(s * 40f * move, 0, 0);
        Vector3 legRRot = new Vector3(-s * 40f * move, 0, 0);
        float tailWag = Mathf.Sin(t * 2.5f) * 12f + Mathf.Sin(walkPhase) * 15f * move;
        float lid = 0.15f;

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
        model.localPosition = Vector3.Lerp(model.localPosition, modelPos, k);
        model.localRotation = (state == State.Dodge || state == State.Attack || state == State.Down || state == State.Emote)
            ? Quaternion.Euler(modelRot) : Quaternion.Slerp(model.localRotation, Quaternion.Euler(modelRot), k);
        body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(bodyRot), k);
        body.localScale = Vector3.Lerp(body.localScale, bodyScale, k);
        head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(headRot), k);
        jaw.localRotation = Quaternion.Slerp(jaw.localRotation, Quaternion.Euler(jawOpen, 0, 0), k);
        armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(armLRot), k);
        armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(armRRot), k);
        legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(legLRot), k);
        legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(legRRot), k);
        for (int i = 0; i < tail.Length; i++)
        {
            float lag = Mathf.Sin(t * 2.5f - i * 0.6f) * 6f;
            tail[i].localRotation = Quaternion.Slerp(tail[i].localRotation, Quaternion.Euler(-4f + i * 3f, tailWag * 0.35f + lag, 0), k);
        }
        float lidAngle = Mathf.Lerp(-10f, 70f, lid);
        eyeLidL.localRotation = Quaternion.Euler(lidAngle, 0, 0);
        eyeLidR.localRotation = Quaternion.Euler(lidAngle, 0, 0);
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
