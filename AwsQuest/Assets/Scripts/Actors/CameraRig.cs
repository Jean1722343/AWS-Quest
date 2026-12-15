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
    float autoTimer, currentDist, yawGoal, pitchGoal = 22f, holdOut, fov = 55f;
    bool goalInit;
    Vector3 smoothTarget, lookAhead, focusShift, lastTarget;
    readonly RaycastHit[] camHits = new RaycastHit[16];

    /// <summary>
    /// El jugador acaba de pegar, saltar, rodar o lanzar un hechizo: la cámara se queda como está. No gira sola
    /// (ni para ponerse detrás de Cody ni para buscar al jefe) hasta que pase ese tiempo sin más acciones.
    /// </summary>
    public void Quiet(float seconds = 2.6f) { quiet = Mathf.Max(quiet, seconds); }
    float quiet, bossZoom = 1f;
    bool seeking;

    /// <summary>Zoom con dos dedos (o la rueda): acerca o aleja la cámara y lo recuerda.</summary>
    public void Zoom(float amount)
    {
        distance = Mathf.Clamp(distance - amount, 6f, 16f);
        PlayerPrefs.SetFloat("camdist", distance);
        autoTimer = Mathf.Max(autoTimer, 1f);
    }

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
        var rig = go.AddComponent<CameraRig>();
        rig.distance = Mathf.Clamp(PlayerPrefs.GetFloat("camdist", 10f), 6f, 16f);
        return rig;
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
        smoothTarget = lastTarget = target.position;
        lookAhead = focusShift = Vector3.zero;
        currentDist = 0f;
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
            autoTimer = 1.6f;
            dragInput = Vector2.zero;
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        // Solo con un ratón de verdad: en pantallas táctiles, dos dedos (moverte y pulsar un botón a la vez)
        // contaban como «clic derecho» y la cámara giraba sin control
        if (Game.MouseOk && Game.MouseLook)
        {
            // Ratón capturado: la cámara sigue al ratón todo el rato, como en los juegos de PC
            Vector2 md = Game.MouseDelta;
            yawGoal += Mathf.Clamp(md.x * 2.2f, -40f, 40f);
            pitchGoal = Mathf.Clamp(pitchGoal - Mathf.Clamp(md.y * 1.5f, -25f, 25f), 5f, 60f);
            autoTimer = 2.5f;
        }
        else if (Game.MouseOk && Input.GetMouseButton(1))
        {
            yawGoal += Input.GetAxis("Mouse X") * 4f;
            pitchGoal = Mathf.Clamp(pitchGoal - Input.GetAxis("Mouse Y") * 3f, 5f, 60f);
            autoTimer = 2.5f;
        }
        if (Game.MouseOk && Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f) Zoom(Input.mouseScrollDelta.y);
        // Las flechas del teclado giran la cámara: se juega entero sin soltar el teclado (y sin ratón en un portátil)
        if (Game.Desktop && Game.I != null && !Game.I.Paused)
        {
            float ax = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float ay = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            if (ax != 0f || ay != 0f)
            {
                yawGoal += ax * 130f * Time.unscaledDeltaTime;
                pitchGoal = Mathf.Clamp(pitchGoal - ay * 55f * Time.unscaledDeltaTime, 5f, 60f);
                autoTimer = 2.5f;
            }
        }
#endif
        autoTimer -= dt;
        quiet -= dt;
        bool calm = quiet > 0f;   // en plena acción (golpes, saltos, hechizos): la cámara no gira sola

        // Con un jefe activo, la cámara lo busca sola si lo pierdes de vista. Fuera de combate solo se coloca
        // detrás de Cody poco a poco mientras corres sin tocarla (nunca da bandazos al cambiar de dirección).
        var pl = Player.I;
        if (focus != null && autoTimer <= 0f)
        {
            Vector3 d = focus.position - target.position;
            d.y = 0;
            if (d.sqrMagnitude > 1f)
            {
                float want = Quaternion.LookRotation(d).eulerAngles.y;
                float off = Mathf.Abs(Mathf.DeltaAngle(yawGoal, want));
                // Deprisa si el jefe está fuera de la pantalla, despacio si ya se ve
                // En plena acción solo gira si el jefe se ha salido de la pantalla, y despacio
                // El jefe solo arrastra la cámara cuando se sale de la pantalla; en cuanto vuelve a verse, la deja quieta
                if (off > 52f) seeking = true; else if (off < 28f) seeking = false;
                if (seeking) yawGoal = Mathf.MoveTowardsAngle(yawGoal, want, dt * (calm ? 40f : 70f));
            }
        }
        else if (focus == null && autoTimer <= 0f && !calm && FollowMode && pl != null && pl.moveInput.sqrMagnitude > 0.3f)
        {
            // Seguimiento suave: entra poco a poco y es más lento cuanto más alineada está ya la cámara
            float diff = Mathf.DeltaAngle(yawGoal, target.eulerAngles.y);
            float ramp = Mathf.Clamp01(Mathf.Min(-autoTimer, -quiet) / 0.8f);
            if (Mathf.Abs(diff) < 120f) yawGoal += Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), 50f) / 50f * 32f * ramp * dt;
            // Si dejaste la cámara muy picada o muy rasante, vuelve despacio a una vista cómoda
            if (autoTimer < -2.5f && quiet < -2.5f) pitchGoal = Mathf.Lerp(pitchGoal, Mathf.Clamp(pitchGoal, 16f, 32f), 1f - Mathf.Exp(-dt * 0.8f));
        }
        float k = 1f - Mathf.Exp(-dt * 18f);
        yaw = Mathf.LerpAngle(yaw, yawGoal, k);
        pitch = Mathf.Lerp(pitch, pitchGoal, k);

        // Horizontal ágil; vertical suave y anclada al suelo para que los saltos no sacudan la cámara
        Vector3 tp = target.position;
        // Salto: la cámara sube solo una parte de lo que sube Cody, tomando como referencia la altura desde la que saltó.
        // Al despegar y al aterrizar las dos alturas coinciden, así que no hay ningún bote.
        float wantY = tp.y;
        if (pl != null && !pl.Grounded)
        {
            // Un salto normal no mueve la cámara: se queda a la altura desde la que saltó. Solo acompaña a Cody
            // si sube mucho (más de 3,2 m) o cae por un desnivel (más de 1,5 m), para no perderlo de vista.
            float off = tp.y - pl.GroundY;
            wantY = pl.GroundY + (off > 3.2f ? off - 3.2f : off < -1.5f ? off + 1.5f : 0f);
        }
        float sx = 1f - Mathf.Exp(-dt * 10f), sy = 1f - Mathf.Exp(-dt * 9f);
        if ((smoothTarget - tp).sqrMagnitude > 900f) { smoothTarget = lastTarget = tp; lookAhead = Vector3.zero; }   // teletransportes (casas, torres)
        smoothTarget = new Vector3(Mathf.Lerp(smoothTarget.x, tp.x, sx), Mathf.Lerp(smoothTarget.y, wantY, sy), Mathf.Lerp(smoothTarget.z, tp.z, sx));

        // Mirar un poco por delante: al correr se ve más de hacia dónde vas que de lo que dejas atrás
        Vector3 vel = (tp - lastTarget) / Mathf.Max(dt, 0.0001f);
        lastTarget = tp;
        vel.y = 0f;
        // (Sin adelanto de la mirada: desplazaba el encuadre con cada golpe, salto o frenazo)
        lookAhead = Vector3.Lerp(lookAhead, Vector3.zero, 1f - Mathf.Exp(-dt * 4f));

        // Combate contra un jefe: el encuadre se desplaza hacia él y la cámara se aleja según lo lejos que esté,
        // para que Cody y el jefe quepan siempre en pantalla
        float dist = distance;
        Vector3 shift = Vector3.zero;
        float zoomGoal = 1f;
        if (focus != null)
        {
            // El encuadre sigue centrado en Cody (antes se desplazaba hacia el jefe y mareaba): solo se abre un poco,
            // y despacio, para que quepan los dos
            Vector3 toBoss = focus.position - tp;
            toBoss.y = 0f;
            zoomGoal = Mathf.Lerp(1.12f, 1.45f, Mathf.InverseLerp(8f, 30f, toBoss.magnitude));
        }
        else seeking = false;
        bossZoom = Mathf.Lerp(bossZoom, zoomGoal, 1f - Mathf.Exp(-dt * 1.2f));
        dist *= bossZoom;
        focusShift = Vector3.Lerp(focusShift, shift, 1f - Mathf.Exp(-dt * 3f));
        // Vista rasante: la cámara se acerca para no arrastrarse por el suelo; vista picada: se aleja un poco
        dist *= Mathf.Lerp(0.78f, 1f, Mathf.InverseLerp(5f, 20f, pitch)) * Mathf.Lerp(1f, 1.12f, Mathf.InverseLerp(40f, 60f, pitch));

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        Vector3 pivot = smoothTarget + Vector3.up * 2f + lookAhead + focusShift;
        Vector3 pos = pivot - rot * Vector3.forward * dist;

        // Choque con el mundo: la cámara nunca atraviesa el terreno (ni las paredes dentro de una casa). Se acerca
        // casi al instante y vuelve a alejarse despacio tras una breve espera, para que no bombee al pasar junto a algo.
        // Árboles, casas y farolas no la empujan: se vuelven transparentes (OcclusionFader).
        Vector3 dir = pos - pivot;
        float full = dir.magnitude;
        Vector3 dirN = dir / Mathf.Max(full, 0.001f);
        float wanted = full;
        int n = Physics.SphereCastNonAlloc(pivot, 0.35f, dirN, camHits, full, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = camHits[i].collider;
            if (c == null || camHits[i].distance <= 0f || camHits[i].distance >= wanted) continue;
            if (c.attachedRigidbody != null) continue;
            bool solid = c is MeshCollider || (Interior.Inside && c.bounds.size.magnitude > 5f);
            if (!solid || c.GetComponentInParent<Player>() != null || c.GetComponentInParent<Unit>() != null) continue;
            wanted = camHits[i].distance;
        }
        wanted = Mathf.Max(1.8f, wanted - 0.2f);
        if (currentDist <= 0f) currentDist = wanted;
        if (wanted < currentDist)
        {
            currentDist = Mathf.Lerp(currentDist, wanted, 1f - Mathf.Exp(-dt * 28f));
            holdOut = 0.35f;
        }
        else
        {
            holdOut -= dt;
            if (holdOut <= 0f) currentDist = Mathf.Lerp(currentDist, wanted, 1f - Mathf.Exp(-dt * 3.2f));
        }
        pos = pivot + dirN * currentDist;
        float ground = World.Height(pos.x, pos.z) + 0.9f;
        if (pos.y < ground) pos.y = ground;
        // Sobre el lago, la cámara se queda por encima del agua (salvo al bucear)
        bool diving = pl != null && pl.diving;
        if (!diving && World.Height(pos.x, pos.z) < World.WaterLevel && pos.y < World.WaterLevel + 0.8f) pos.y = World.WaterLevel + 0.8f;

        // Sensación de velocidad al esprintar y un poco más de campo contra los jefes
        float wantFov = focus != null ? 58f : 55f;
        fov = Mathf.Lerp(fov, wantFov, 1f - Mathf.Exp(-dt * 1.5f));
        if (Cam != null) Cam.fieldOfView = fov;

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.5f;
            shake = Mathf.Max(0f, shake - dt * 2.5f);
        }
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(pivot - pos);
    }
}
