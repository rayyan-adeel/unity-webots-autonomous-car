using UnityEngine;

public class AutonomousDriver : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;

    [Header("Lane Boundaries (Z axis)")]
    public float leftBoundaryZ  = -5.2f;
    public float rightBoundaryZ = -10.4f;
    public float laneCenter     = -7.5f;

    [Header("Sensors")]
    public float sensorLength      = 6f;
    public float frontSensorOffset = 2f;
    public float sideSensorLength  = 3f;

    [Header("Layers")]
    public LayerMask curbLayer;
    public LayerMask obstacleLayer;

    [Header("Visual Steering")]
    public Transform carVisual;
    public float maxVisualSteerAngle = 15f;
    private float currentVisualAngle = 0f;

    [Header("Crosswalk")]
    public CrosswalkZone crosswalkZone;
    public float crosswalkDetectDistance = 10f;
    public float crosswalkSlowDistance   = 30f;

    [Header("Traffic Light")]
    public TrafficLightController trafficLight;
    public float trafficLightSlowDistance = 30f;
    public float commitToCrossLineX = -13f; // past this X, car commits to clearing the intersection

    private bool inStopZone = false;
    private bool shouldHoldStill = false;

    private Rigidbody rb;
    private float currentSpeedOverride = -1f;

    private enum State { FollowLane, Swerving, Recovering, Stopped }
    private State state = State.FollowLane;
    private float swerveDirection = 0f;
    private float swerveTimer    = 0f;
    private float recoverTimer   = 0f;

    const float SWERVE_TIME    = 0.4f;
    const float RECOVER_TIME   = 0.8f;
    const float SWERVE_Z_SPEED = 2f;
    const float SWERVE_FWD     = 3f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation |
                         RigidbodyConstraints.FreezePositionY;
    }

    public void EnterStopZone()
    {
        inStopZone = true;
        Debug.Log("Car entered stop zone.");
    }

    public void ExitStopZone()
    {
        inStopZone = false;
        Debug.Log("Car exited stop zone.");
    }

    void FixedUpdate()
    {
        rb.MoveRotation(Quaternion.Euler(0f, 90f, 0f));

        currentSpeedOverride = -1f;
        shouldHoldStill = false;

        if (state == State.Stopped)
        {
            rb.linearVelocity  = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            if (carVisual != null)
                carVisual.localRotation = Quaternion.Euler(0f, 0f, 0f);
            return;
        }

        RunSensors();

        if (shouldHoldStill)
        {
            rb.linearVelocity  = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            if (carVisual != null)
                carVisual.localRotation = Quaternion.Euler(0f, 0f, 0f);
            return;
        }

        MoveForward();
        UpdateVisualSteering();
    }

    void RunSensors()
    {
        float currentZ = transform.position.z;
        float currentX = transform.position.x;

        if (currentZ >= leftBoundaryZ)
        {
            Vector3 pos = transform.position;
            pos.z = leftBoundaryZ - 0.1f;
            rb.MovePosition(pos);
            return;
        }
        if (currentZ <= rightBoundaryZ)
        {
            Vector3 pos = transform.position;
            pos.z = rightBoundaryZ + 0.1f;
            rb.MovePosition(pos);
            return;
        }

        Vector3 origin = transform.position + Vector3.up * 0.5f
                         + Vector3.right * frontSensorOffset;

        bool hitLeft   = CastObstacleRay(origin, new Vector3(1f, 0f,  0.5f).normalized);
        bool hitCenter = CastObstacleRay(origin, Vector3.right);
        bool hitRight  = CastObstacleRay(origin, new Vector3(1f, 0f, -0.5f).normalized);

        Vector3 sideOrigin = transform.position + Vector3.up * 0.3f;
        bool nearCurb = CastCurbRay(sideOrigin, Vector3.back);

        float distToLeft  = Mathf.Abs(currentZ - leftBoundaryZ);
        float distToRight = Mathf.Abs(currentZ - rightBoundaryZ);

        if (hitCenter || (hitLeft && hitRight))
        {
            Debug.Log("Blockade! Stopping.");
            state = State.Stopped;
            return;
        }

        if (state == State.Swerving || state == State.Recovering)
        {
            HandleSwerveRecovery(nearCurb, currentZ);
            return;
        }

        // Check if car has already committed to clearing the intersection
        bool hasCommittedToCross = currentX > commitToCrossLineX;

        if (state == State.FollowLane)
        {
            // --- Traffic light stop zone ---
            // Only stop for red if we haven't already committed to crossing
            if (trafficLight != null && inStopZone && !hasCommittedToCross)
            {
                if (trafficLight.CarsMustStop)
                {
                    shouldHoldStill = true;
                    Debug.Log("RED LIGHT - Stopping at stop line.");
                    return;
                }

                if (trafficLight.CarsShouldSlow)
                {
                    currentSpeedOverride = 2f;
                    Debug.Log("YELLOW LIGHT - Slowing.");
                }
            }

            // --- If already past stop line on red, commit to clearing intersection ---
            if (trafficLight != null && inStopZone && hasCommittedToCross &&
                trafficLight.CarsMustStop)
            {
                Debug.Log("Past commit line — clearing intersection.");
            }

            // --- Slow down approaching traffic light ---
            if (trafficLight != null && !inStopZone)
            {
                float distToLight = crosswalkZone != null
                    ? Mathf.Abs(transform.position.x - crosswalkZone.transform.position.x)
                    : float.MaxValue;

                if (trafficLight.CarsMustStop &&
                    distToLight < trafficLightSlowDistance &&
                    distToLight > 2f)
                {
                    float t = Mathf.InverseLerp(trafficLightSlowDistance, 2f, distToLight);
                    currentSpeedOverride = Mathf.Lerp(speed, 1f, t);
                }
            }

            // --- Crosswalk safety override (always active - safety) ---
            if (crosswalkZone != null)
            {
                float distToCrosswalk = Mathf.Abs(
                    transform.position.x - crosswalkZone.transform.position.x
                );

                if (crosswalkZone.PedestriansAreCrossing &&
                    distToCrosswalk < crosswalkDetectDistance &&
                    !hasCommittedToCross)
                {
                    shouldHoldStill = true;
                    Debug.Log("Pedestrians crossing! Stopping (safety override).");
                    return;
                }

                if (distToCrosswalk < crosswalkSlowDistance &&
                    distToCrosswalk >= crosswalkDetectDistance &&
                    !hitLeft && !hitCenter && !hitRight &&
                    currentSpeedOverride < 0f)
                {
                    currentSpeedOverride = 2.5f;
                }
            }
        }

        if (state == State.FollowLane)
        {
            if (hitLeft || hitRight)
            {
                if (hitLeft && !hitRight)
                {
                    if (distToRight > 1.5f && !nearCurb)
                    {
                        swerveDirection = -1f;
                        Debug.Log("Obstacle on left! Swerving right...");
                    }
                    else
                    {
                        state = State.Stopped;
                        Debug.Log("No space! Stopping.");
                        return;
                    }
                }
                else if (hitRight && !hitLeft)
                {
                    if (distToLeft > 1.5f)
                    {
                        swerveDirection = 1f;
                        Debug.Log("Obstacle on right! Swerving left...");
                    }
                    else
                    {
                        state = State.Stopped;
                        Debug.Log("No space! Stopping.");
                        return;
                    }
                }
                else
                {
                    if (distToLeft > 1.5f)
                    {
                        swerveDirection = 1f;
                        Debug.Log("Center obstacle! Swerving left...");
                    }
                    else if (distToRight > 1.5f && !nearCurb)
                    {
                        swerveDirection = -1f;
                        Debug.Log("Center obstacle! Swerving right...");
                    }
                    else
                    {
                        state = State.Stopped;
                        Debug.Log("No space! Stopping.");
                        return;
                    }
                }

                state = State.Swerving;
                swerveTimer = 0f;
            }
        }
    }

    void HandleSwerveRecovery(bool nearCurb, float currentZ)
    {
        if (state == State.Swerving)
        {
            swerveTimer += Time.fixedDeltaTime;

            if (currentZ >= leftBoundaryZ - 0.5f)
            {
                swerveDirection = -1f;
                Debug.Log("Swerve: near center line!");
            }
            if (nearCurb || currentZ <= rightBoundaryZ + 0.5f)
            {
                swerveDirection = 1f;
                Debug.Log("Swerve: near curb!");
            }

            if (swerveTimer >= SWERVE_TIME)
            {
                state = State.Recovering;
                recoverTimer = 0f;
                Debug.Log("Recovering...");
            }
        }
        else if (state == State.Recovering)
        {
            recoverTimer += Time.fixedDeltaTime;
            if (recoverTimer >= RECOVER_TIME)
            {
                swerveDirection = 0f;
                state = State.FollowLane;
                Debug.Log("Back in lane!");
            }
        }
    }

    void UpdateVisualSteering()
    {
        float targetAngle = 0f;

        if (state == State.Swerving)
            targetAngle = -swerveDirection * maxVisualSteerAngle;
        else if (state == State.Recovering)
            targetAngle = swerveDirection * (maxVisualSteerAngle * 0.4f);
        else
            targetAngle = 0f;

        currentVisualAngle = Mathf.Lerp(
            currentVisualAngle,
            targetAngle,
            8f * Time.fixedDeltaTime
        );

        if (carVisual != null)
            carVisual.localRotation = Quaternion.Euler(0f, currentVisualAngle, 0f);
    }

    bool CastObstacleRay(Vector3 origin, Vector3 direction)
    {
        Debug.DrawRay(origin, direction * sensorLength, Color.red);
        return Physics.Raycast(origin, direction, sensorLength, obstacleLayer);
    }

    bool CastCurbRay(Vector3 origin, Vector3 direction)
    {
        Debug.DrawRay(origin, direction * sideSensorLength, Color.blue);
        return Physics.Raycast(origin, direction, sideSensorLength, curbLayer);
    }

    void MoveForward()
    {
        float fwdSpeed;
        if (currentSpeedOverride > 0f)
            fwdSpeed = currentSpeedOverride;
        else
            fwdSpeed = (state == State.Swerving || state == State.Recovering)
                       ? SWERVE_FWD : speed;

        float zMove = 0f;

        if (state == State.Swerving)
        {
            zMove = swerveDirection * SWERVE_Z_SPEED * Time.fixedDeltaTime;
        }
        else
        {
            float offsetZ = transform.position.z - laneCenter;
            zMove = Mathf.Clamp(-offsetZ * 0.5f, -1f, 1f) * Time.fixedDeltaTime;
        }

        float newZ = Mathf.Clamp(
            transform.position.z + zMove,
            rightBoundaryZ + 0.1f,
            leftBoundaryZ  - 0.1f
        );

        Vector3 newPos = new Vector3(
            transform.position.x + fwdSpeed * Time.fixedDeltaTime,
            transform.position.y,
            newZ
        );

        rb.MovePosition(newPos);
    }
}