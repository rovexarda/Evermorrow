using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform hedef; // Player nesnesi buraya sürüklenecek
    [SerializeField] private float yumusaklik = 5f;
    private Vector3 offset = new Vector3(0f, 0f, -10f);

    void LateUpdate()
    {
        if (hedef == null) return;

        Vector3 hedefKonum = hedef.position + offset;
        transform.position = Vector3.Lerp(transform.position, hedefKonum, yumusaklik * Time.deltaTime);
    }
}