using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; // drag the Player object here
    [SerializeField] private float smoothing = 5f;
    private Vector3 offset = new Vector3(0f, 0f, -10f);

    private const float ShakeSpeed = 28f;
    private static CameraFollow instance;
    private float shake;             // how far the camera shakes now, in world units
    private Vector2 kick;            // a push in the direction of a hit
    private Vector3 shakeOffset;     // added to the position in the last frame

    void Awake() => instance = this;

    // A short knock; a stronger one replaces a weaker one
    public static void Shake(float distance)
    {
        if (instance != null) instance.shake = Mathf.Max(instance.shake, distance);
    }

    // Pushes the view in the direction of a hit; it glides back at once
    public static void Kick(Vector2 push)
    {
        if (instance != null) instance.kick = push;
    }

    void LateUpdate()
    {
        transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;
        if (target == null) return;

        Vector3 targetPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothing * Time.deltaTime);

        if (Time.timeScale == 0f) { shake = 0f; kick = Vector2.zero; return; }   // a menu is open
        if (shake <= 0f && kick == Vector2.zero) return;
        // real time, so it goes on during the hit stop
        float time = Time.unscaledTime * ShakeSpeed;
        shakeOffset = new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f) * (2f * shake) + (Vector3)kick;
        transform.position += shakeOffset;
        kick = Vector2.MoveTowards(kick, Vector2.zero, (9f * kick.magnitude + 0.1f) * Time.unscaledDeltaTime);
        shake = Mathf.MoveTowards(shake, 0f, (6f * shake + 0.1f) * Time.unscaledDeltaTime);
    }

    // Jump straight to the target (used when the player is moved instantly)
    public void SnapToTarget()
    {
        shakeOffset = Vector3.zero;
        if (target != null) transform.position = target.position + offset;
    }
}
