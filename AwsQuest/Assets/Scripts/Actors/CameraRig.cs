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
    float autoTimer;
    Vector3 smoothTarget;

    public static CameraRig Create()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        go.AddComponent<AudioListener>();
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 290f;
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
        if (target == null) return;
        float dt = Time.unscaledDeltaTime;

        if (dragInput.sqrMagnitude > 0.0001f)
        {
            yaw += dragInput.x;
            pitch = Mathf.Clamp(pitch - dragInput.y, 5f, 65f);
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
        else if (autoTimer <= 0f && Player.I != null && Player.I.moveInput.sqrMagnitude > 0.3f)
        {
            yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, dt * 0.8f);
        }

        smoothTarget = Vector3.Lerp(smoothTarget, target.position, 1f - Mathf.Exp(-dt * 10f));
        float dist = distance * (focus != null ? 1.35f : 1f);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        Vector3 pivot = smoothTarget + Vector3.up * 2f;
        Vector3 pos = pivot - rot * Vector3.forward * dist;

        // Evitar meter la cámara dentro del terreno o de edificios
        float ground = World.Height(pos.x, pos.z) + 1f;
        if (pos.y < ground) pos.y = ground;
        RaycastHit hit;
        Vector3 dir = pos - pivot;
        if (Physics.SphereCast(pivot, 0.3f, dir.normalized, out hit, dir.magnitude, ~0, QueryTriggerInteraction.Collide)
            && hit.collider.GetComponentInParent<Player>() == null)
            pos = pivot + dir.normalized * Mathf.Max(1.5f, hit.distance - 0.2f);

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.5f;
            shake = Mathf.Max(0f, shake - dt * 2.5f);
        }
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(pivot - pos);
    }
}
