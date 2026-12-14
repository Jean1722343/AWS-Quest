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
    float autoTimer, currentDist;
    Vector3 smoothTarget;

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
        Cam = cam;
        return go.AddComponent<CameraRig>();
    }

    public static void Shake(float amount) { shake = Mathf.Max(shake, amount); }

    public void SnapBehind()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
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
            Vector3 camPos = head + face * 5.2f + side * (1.6f + Mathf.Sin(t) * 0.8f) + Vector3.up * (0.5f + Mathf.Sin(t * 0.7f) * 0.2f);
            transform.position = Vector3.Lerp(transform.position, camPos, 1f - Mathf.Exp(-dt * 2f));
            // Cody queda a la derecha de la pantalla, el menú a la izquierda
            transform.rotation = Quaternion.LookRotation(head + side * 2.1f - transform.position);
            return;
        }

        if (dragInput.sqrMagnitude > 0.0001f)
        {
            yaw += Mathf.Clamp(dragInput.x, -25f, 25f);
            pitch = Mathf.Clamp(pitch - Mathf.Clamp(dragInput.y, -15f, 15f), 5f, 65f);
            autoTimer = 2.5f;
            dragInput = Vector2.zero;
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * 4f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, 5f, 65f);
            autoTimer = 2.5f;
        }
        distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y, 6f, 16f);
#endif
        autoTimer -= dt;

        // Con un jefe activo, la cámara encuadra a ambos.
        if (focus != null && autoTimer <= 0f)
        {
            Vector3 d = focus.position - target.position;
            d.y = 0;
            if (d.sqrMagnitude > 1f) yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(d).eulerAngles.y, dt * 2f);
        }
        else if (autoTimer <= 0f && Player.I != null)
        {
            // Solo se recoloca detrás de Cody cuando avanza recto hacia delante (nunca al ir de lado),
            // así la cámara no da bandazos al cambiar de dirección.
            Vector2 mi = Player.I.moveInput;
            if (mi.y > 0.7f && Mathf.Abs(mi.x) < 0.25f)
                yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, dt * 0.35f);
        }

        smoothTarget = Vector3.Lerp(smoothTarget, target.position, 1f - Mathf.Exp(-dt * 10f));
        float dist = distance * (focus != null ? 1.35f : 1f);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        Vector3 pivot = smoothTarget + Vector3.up * 2f;
        Vector3 pos = pivot - rot * Vector3.forward * dist;

        // Evitar meter la cámara dentro de edificios o árboles, acercándola con suavidad
        RaycastHit hit;
        Vector3 dir = pos - pivot;
        float wanted = dir.magnitude;
        if (Physics.SphereCast(pivot, 0.35f, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Collide)
            && hit.collider.GetComponentInParent<Player>() == null)
            wanted = Mathf.Max(2.5f, hit.distance - 0.2f);
        float speed = wanted < currentDist ? 8f : 2.5f;
        currentDist = Mathf.Lerp(currentDist <= 0f ? wanted : currentDist, wanted, 1f - Mathf.Exp(-dt * speed));
        pos = pivot + dir.normalized * currentDist;
        float ground = World.Height(pos.x, pos.z) + 1f;
        if (pos.y < ground) pos.y = Mathf.Lerp(pos.y, ground, 1f - Mathf.Exp(-dt * 20f));

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.5f;
            shake = Mathf.Max(0f, shake - dt * 2.5f);
        }
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(pivot - pos);
    }
}
