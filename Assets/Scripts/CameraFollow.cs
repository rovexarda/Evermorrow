using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target; // drag the Player object here
    [SerializeField] private float smoothing = 5f;
    private Vector3 offset = new Vector3(0f, 0f, -10f);

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 targetPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothing * Time.deltaTime);
    }

    // Jump straight to the target (used when the player is moved instantly)
    public void SnapToTarget()
    {
        if (target != null) transform.position = target.position + offset;
    }
}
