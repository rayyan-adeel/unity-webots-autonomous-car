using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 3, -6);

    void LateUpdate()
    {
        if (target == null) return;

        // Snap directly instead of lerping - eliminates shake
        Vector3 desiredPosition = target.position + target.rotation * offset;
        transform.position = desiredPosition;
        transform.LookAt(target);
    }
}