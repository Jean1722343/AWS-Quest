using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Joystick táctil en pantalla. También funciona con el ratón en el editor.</summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform knob;
    public Vector2 Value { get; private set; }

    public void OnPointerDown(PointerEventData e) { OnDrag(e); }

    public void OnDrag(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return;
        float radius = rt.rect.width * 0.5f;
        Value = Vector2.ClampMagnitude((local - rt.rect.center) / radius, 1f);
        knob.anchoredPosition = Value * radius * 0.6f;
    }

    public void OnPointerUp(PointerEventData e) { ResetStick(); }

    void OnDisable() { ResetStick(); }

    void ResetStick()
    {
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
}

/// <summary>Movimiento de Dino con joystick (móvil) o flechas/WASD (editor).</summary>
public class PlayerController : MonoBehaviour
{
    public VirtualJoystick joystick;
    public float speed = 7f;

    CharacterController cc;
    Transform model, legL, legR;
    float walkT;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        model = transform.Find("Model");
        legL = model.Find("LegL");
        legR = model.Find("LegR");
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        if (!GameManager.I.Busy)
        {
            if (joystick != null) input = joystick.Value;
#if ENABLE_LEGACY_INPUT_MANAGER
            input += new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 dir = new Vector3(input.x, 0f, input.y);
        cc.SimpleMove(dir * speed);

        bool moving = dir.sqrMagnitude > 0.01f;
        if (moving)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * Time.deltaTime);
            walkT += Time.deltaTime * 12f * dir.magnitude;
        }
        float s = moving ? Mathf.Sin(walkT) : 0f;
        model.localPosition = new Vector3(0f, Mathf.Abs(s) * 0.12f, 0f);
        legL.localPosition = new Vector3(-0.35f, 0.3f, s * 0.25f);
        legR.localPosition = new Vector3(0.35f, 0.3f, -s * 0.25f);
    }

    public void Teleport(Vector3 position)
    {
        cc.enabled = false;
        transform.position = position;
        cc.enabled = true;
    }
}

/// <summary>Cámara en tercera persona con ángulo fijo.</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float distance = 17f;

    void LateUpdate()
    {
        if (target == null) return;
        transform.rotation = WorldBuilder.CameraRotation;
        Vector3 goal = target.position + Vector3.up * 1.2f - transform.forward * distance;
        transform.position = Vector3.Lerp(transform.position, goal, 8f * Time.deltaTime);
    }
}

/// <summary>Enemigo que ronda alrededor de su punto de aparición.</summary>
public class EnemyActor : MonoBehaviour
{
    public Vector3 home;
    public float radius = 1.5f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        transform.position = home + new Vector3(Mathf.Cos(t) * radius, Mathf.Abs(Mathf.Sin(t * 4f)) * 0.25f, Mathf.Sin(t) * radius);
    }
}
