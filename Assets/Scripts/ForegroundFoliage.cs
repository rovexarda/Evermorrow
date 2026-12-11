using UnityEngine;

// Screen-anchored foreground foliage (leaves and pine tips along the bottom edge of the screen).
// Each piece keeps its place relative to a screen side, sways gently and lags a little
// behind camera movement (parallax), so it feels closer to the viewer than the map.
[DefaultExecutionOrder(100)] // after CameraFollow
public class ForegroundFoliage : MonoBehaviour
{
    public enum Anchor { Left = -1, Center = 0, Right = 1 }

    [System.Serializable]
    public class Piece
    {
        public Transform target;
        public Anchor anchor;
        public Vector2 offset;         // units from the anchored side / bottom edge
        public float swayAmount = 0.05f;
        public float swaySpeed = 0.8f;
        [HideInInspector] public float phase;
        [HideInInspector] public Vector3 baseScale;
    }

    [SerializeField] private Camera viewCamera;
    [SerializeField] private float planeZ = 0f;           // world plane the pieces sit on
    [SerializeField] private float parallax = 0.12f;      // how far pieces trail camera motion
    [SerializeField] private float maxParallax = 0.35f;
    [SerializeField] private float parallaxSmoothing = 4f;
    [SerializeField, Range(0.3f, 1.5f)] private float sizeScale = 1f; // overall size of the foliage on screen
    [SerializeField] private float referenceHalfHeight = 10f; // layout was authored for this visible half-height
    [SerializeField] private Piece[] pieces;

    private Vector3 lastCameraPosition;
    private Vector2 lag;

    void Start()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        lastCameraPosition = viewCamera.transform.position;
        foreach (var p in pieces)
        {
            p.phase = Random.Range(0f, Mathf.PI * 2f);
            if (p.target != null) p.baseScale = p.target.localScale;
        }
    }

    void LateUpdate()
    {
        if (viewCamera == null) return;
        var cam = viewCamera.transform.position;

        // Parallax: drift opposite to camera motion, then ease back
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector2 velocity = (cam - lastCameraPosition) / dt;
        lastCameraPosition = cam;
        Vector2 targetLag = Vector2.ClampMagnitude(-velocity * parallax, maxParallax);
        lag = Vector2.Lerp(lag, targetLag, 1f - Mathf.Exp(-parallaxSmoothing * dt));

        // Visible half-size on the plane
        float distance = planeZ - cam.z;
        float halfH = viewCamera.orthographic ? viewCamera.orthographicSize
                    : distance * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfW = halfH * viewCamera.aspect;

        // Keep the same on-screen size whatever the camera FOV / size is
        float k = halfH / referenceHalfHeight * sizeScale;
        float t = Time.time;
        foreach (var p in pieces)
        {
            if (p.target == null) continue;
            float sway = Mathf.Sin(t * p.swaySpeed + p.phase) * p.swayAmount;
            float x = cam.x + (int)p.anchor * halfW + (p.offset.x + sway + lag.x) * k;
            float y = cam.y - halfH + (p.offset.y + lag.y * 0.5f) * k;
            p.target.localScale = p.baseScale * k;
            p.target.position = new Vector3(x, y, planeZ);
        }
    }
}
