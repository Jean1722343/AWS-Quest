using UnityEngine;

/// <summary>Cámara en tercera persona: órbita con el dedo, se coloca detrás de Cody al correr, temblores y encuadre de jefes.</summary>
public class CameraRig : MonoBehaviour
{
    public static Camera Cam { get; private set; }
    static float shake;

    public Transform target;
    public float yaw, pitch = 22f, distance = 10f;
    public Vector2 dragInput;     // grados por fotograma desde el HUD
    public Transform focus;       // jefe activo (encuadre)
    public bool titleMode;        // pantalla de título: la cámara presenta a Cody
    public bool cinematic;        // la mueve la cinemática de introducción
    float autoTimer, currentDist, yawGoal, pitchGoal = 22f;
    bool goalInit;
    Vector3 smoothTarget;

    /// <summary>Dirección "adelante" estable (sin temblores ni suavizado) para mover al jugador.</summary>
    public Vector3 Forward { get { return Quaternion.Euler(0, goalInit ? yawGoal : yaw, 0) * Vector3.forward; } }

    public static CameraRig Create()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        go.AddComponent<AudioListener>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 340f;
        cam.clearFlags = CameraClearFlags.Skybox;
        // Rendimiento: la hierba y los adornos pequeños (capa 8) solo se dibujan cerca; los árboles (capa 9), a media distancia
        var cull = new float[32];
        cull[8] = 75f;
        cull[9] = 210f;
        cam.layerCullDistances = cull;
        cam.layerCullSpherical = true;
        Cam = cam;
        go.AddComponent<OcclusionFader>();
        return go.AddComponent<CameraRig>();
    }

    public static void Shake(float amount) { shake = Mathf.Max(shake, amount); }

    // Preferencias de cámara (Menú > Ajustes)
    public static readonly string[] SensNames = { "Baja", "Media", "Alta" };
    static readonly float[] SensValues = { 1f, 1.5f, 2.1f };
    public static int SensLevel { get { return Mathf.Clamp(PlayerPrefs.GetInt("camsens", 1), 0, 2); } set { PlayerPrefs.SetInt("camsens", value); } }
    static float Sensitivity { get { return SensValues[SensLevel]; } }
    public static bool FollowMode { get { return PlayerPrefs.GetInt("camfollow", 1) == 1; } set { PlayerPrefs.SetInt("camfollow", value ? 1 : 0); } }

    public void SnapBehind()
    {
        if (target == null) return;
        yaw = yawGoal = target.eulerAngles.y;
        goalInit = true;
        smoothTarget = target.position;
    }

    void LateUpdate()
    {
        if (target == null || cinematic) return;
        float dt = Time.unscaledDeltaTime;
        if (titleMode)
        {
            float t = Time.unscaledTime * 0.15f;
            Vector3 face = target.forward;
            Vector3 head = target.position + Vector3.up * 1.6f;
            Vector3 side = Vector3.Cross(Vector3.up, face);
            Vector3 camPos = head + face * 5.2f - side * (1.3f + Mathf.Sin(t) * 0.7f) + Vector3.up * (0.5f + Mathf.Sin(t * 0.7f) * 0.2f);
            transform.position = Vector3.Lerp(transform.position, camPos, 1f - Mathf.Exp(-dt * 2f));
            // Cody queda a la derecha de la pantalla, el menú a la izquierda
            transform.rotation = Quaternion.LookRotation(head + side * 3.1f - transform.position);
            return;
        }

        if (!goalInit) { yawGoal = yaw; pitchGoal = pitch; goalInit = true; }
        if (dragInput.sqrMagnitude > 0.0001f)
        {
            float sens = Sensitivity;
            yawGoal += Mathf.Clamp(dragInput.x * sens, -22f, 22f);
            pitchGoal = Mathf.Clamp(pitchGoal - Mathf.Clamp(dragInput.y * sens, -14f, 14f), 5f, 60f);
            autoTimer = 2f;
            dragInput = Vector2.zero;
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(1))
        {
            yawGoal += Input.GetAxis("Mouse X") * 4f;
            pitchGoal = Mathf.Clamp(pitchGoal - Input.GetAxis("Mouse Y") * 3f, 5f, 60f);
            autoTimer = 2.5f;
        }
        distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y, 6f, 16f);
#endif
        autoTimer -= dt;

        // Con un jefe activo, la cámara lo encuadra poco a poco. Fuera de combate NO gira sola:
        // el jugador controla la cámara (así nunca da bandazos al cambiar de dirección).
        if (focus != null && autoTimer <= 0f)
        {
            Vector3 d = focus.position - target.position;
            d.y = 0;
            if (d.sqrMagnitude > 1f) yawGoal = Mathf.MoveTowardsAngle(yawGoal, Quaternion.LookRotation(d).eulerAngles.y, dt * 40f);
        }
        else if (focus == null && autoTimer <= 0f && FollowMode && Player.I != null && Player.I.moveInput.sqrMagnitude > 0.3f)
        {
            // Seguimiento suave: si no tocas la cámara, se coloca poco a poco detrás de Cody (nunca cuando camina hacia la cámara)
            float diff = Mathf.DeltaAngle(yawGoal, target.eulerAngles.y);
            if (Mathf.Abs(diff) < 115f) yawGoal += Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), 50f) / 50f * 28f * dt;
        }
        float k = 1f - Mathf.Exp(-dt * 16f);
        yaw = Mathf.LerpAngle(yaw, yawGoal, k);
        pitch = Mathf.Lerp(pitch, pitchGoal, k);

        // Horizontal ágil; vertical suave y anclada al suelo para que los saltos no sacudan la cámara
        Vector3 tp = target.position;
        float groundY = World.Height(tp.x, tp.z);
        // Salto: la cámara sube solo una parte de lo que sube Cody, tomando como referencia la altura desde la que saltó.
        // Al despegar y al aterrizar las dos alturas coinciden, así que no hay ningún bote.
        var pl = Player.I;
        float wantY = tp.y;
        if (pl != null && !pl.Grounded)
        {
            wantY = Mathf.Lerp(pl.GroundY, tp.y, 0.45f);
            wantY = Mathf.Clamp(wantY, tp.y - 2.2f, tp.y + 2.2f);   // en caídas largas, no perder de vista a Cody
        }
        float sx = 1f - Mathf.Exp(-dt * 10f), sy = 1f - Mathf.Exp(-dt * 9f);
        if (Mathf.Abs(smoothTarget.y - tp.y) > 30f) smoothTarget.y = tp.y;   // teletransportes (casas, torres)
        smoothTarget = new Vector3(Mathf.Lerp(smoothTarget.x, tp.x, sx), Mathf.Lerp(smoothTarget.y, wantY, sy), Mathf.Lerp(smoothTarget.z, tp.z, sx));
        float dist = distance * (focus != null ? 1.35f : 1f);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        Vector3 pivot = smoothTarget + Vector3.up * 2f;
        Vector3 pos = pivot - rot * Vector3.forward * dist;

        // Evitar meter la cámara dentro de edificios o árboles, acercándola con suavidad
        RaycastHit hit;
        Vector3 dir = pos - pivot;
        float wanted = dir.magnitude;
        // Solo paredes y terreno: ni triggers, ni personajes, ni enemigos (evita acercamientos bruscos).
        if (Physics.SphereCast(pivot, 0.3f, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Player>() == null && hit.collider.GetComponentInParent<Unit>() == null
            && hit.collider.attachedRigidbody == null
            && (hit.collider is MeshCollider || (Interior.Inside && hit.collider.bounds.size.magnitude > 5f)))   // solo el terreno (y las paredes dentro de una casa): lo demás se vuelve transparente
            wanted = Mathf.Max(3.5f, hit.distance - 0.2f);
        float speed = wanted < currentDist ? 6f : 2f;
        currentDist = Mathf.Lerp(currentDist <= 0f ? wanted : currentDist, wanted, 1f - Mathf.Exp(-dt * speed));
        pos = pivot + dir.normalized * currentDist;
        float ground = World.Height(pos.x, pos.z) + 1f;
        if (pos.y < ground) pos.y = Mathf.Lerp(pos.y, ground, 1f - Mathf.Exp(-dt * 20f));
        // Sobre el lago, la cámara se queda por encima del agua (salvo al bucear)
        bool diving = Player.I != null && Player.I.diving;
        if (!diving && World.Height(pos.x, pos.z) < World.WaterLevel && pos.y < World.WaterLevel + 0.8f) pos.y = World.WaterLevel + 0.8f;

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.5f;
            shake = Mathf.Max(0f, shake - dt * 2.5f);
        }
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(pivot - pos);
    }
}
