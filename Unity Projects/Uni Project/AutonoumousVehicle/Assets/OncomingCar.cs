using UnityEngine;

public class OncomingCar : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    public float despawnX = -150f;

    [Header("Detection")]
    public float forwardRaycastLength = 5f;
    public LayerMask carDetectionMask; // assign to detect other oncoming cars

    [Header("Traffic Light")]
    public TrafficLightController trafficLight;
    public TrafficStopZone stopZone; // optional — only stops if assigned
    public float stopLineX = 5f; // X position to stop at when red (in front of crosswalk)
    public float stopDetectDistance = 8f;
    public float slowDistance = 14f;

    [Header("Crosswalk Safety")]
    public CrosswalkZone crosswalkZone;
    public float crosswalkDetectDistance = 10f;

    [Header("Coloring")]
    public Color carColor = Color.white;

    private Rigidbody rb;
    private bool isHalted = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.FreezeRotation |
                             RigidbodyConstraints.FreezePositionY;
        }

        ApplyColor();
    }

    void ApplyColor()
    {
        // Use MaterialPropertyBlock so we don't create new material instances
        var renderers = GetComponentsInChildren<Renderer>();
        var block = new MaterialPropertyBlock();

        foreach (var r in renderers)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_Color", carColor);
            block.SetColor("_BaseColor", carColor); // URP shader uses _BaseColor
            r.SetPropertyBlock(block);
        }
    }

    public void SetColor(Color c)
    {
        carColor = c;
        ApplyColor();
    }

    void FixedUpdate()
    {
        // Always face -X direction
        if (rb != null)
            rb.MoveRotation(Quaternion.Euler(0f, -90f, 0f));

        isHalted = ShouldStop();

        if (isHalted)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            return;
        }

        // Calculate target speed (slow approaching red light)
        float targetSpeed = speed;

        if (trafficLight != null && trafficLight.CarsShouldSlow)
        {
            float distToStop = transform.position.x - stopLineX;
            if (distToStop > 0f && distToStop < slowDistance)
                targetSpeed = 2f;
        }

        // Move in -X direction
        Vector3 newPos = transform.position + new Vector3(-targetSpeed * Time.fixedDeltaTime, 0f, 0f);

        if (rb != null)
            rb.MovePosition(newPos);
        else
            transform.position = newPos;

        // Despawn at end of road
        if (transform.position.x <= despawnX)
        {
            Destroy(gameObject);
        }
    }

    bool ShouldStop()
    {
        // 1. Check for car directly in front
        Vector3 origin = transform.position + Vector3.up * 0.5f + Vector3.left * 1.5f;
        if (Physics.Raycast(origin, Vector3.left, forwardRaycastLength, carDetectionMask))
        {
            return true;
        }

        // 2. Check traffic light (only if not past the stop line)
        if (trafficLight != null)
        {
            float distToStop = transform.position.x - stopLineX;

            // Must stop only if we're still before the stop line and light is red
            if (distToStop > 0f && distToStop < stopDetectDistance && trafficLight.CarsMustStop)
            {
                return true;
            }
        }

        // 3. Check crosswalk for pedestrians
        if (crosswalkZone != null && crosswalkZone.PedestriansAreCrossing)
        {
            float distToCrosswalk = transform.position.x - crosswalkZone.transform.position.x;
            // Only stop if pedestrians are crossing AND we haven't passed the crosswalk yet
            if (distToCrosswalk > 0f && distToCrosswalk < crosswalkDetectDistance)
            {
                return true;
            }
        }

        return false;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Vector3 origin = transform.position + Vector3.up * 0.5f + Vector3.left * 1.5f;
        Gizmos.DrawLine(origin, origin + Vector3.left * forwardRaycastLength);
    }
}