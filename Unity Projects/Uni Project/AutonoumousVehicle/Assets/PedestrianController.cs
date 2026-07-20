using UnityEngine;

public class PedestrianController : MonoBehaviour
{
    [Header("Waypoints")]
    public Transform waypointA;
    public Transform crosswalkEntry;
    public Transform crosswalkExit;
    public Transform waypointB;

    [Header("Settings")]
    public float walkSpeed = 1.5f;
    public float waitTime  = 2f;
    public bool  isCrossing = false;
    public int   startWaypointIndex = 0; // set different values per pedestrian to spread them out

    [Header("Traffic Light")]
    public TrafficLightController trafficLight;

    private Transform[] waypoints;
    private int     currentWaypoint = 0;
    private bool    goingForward    = true;
    private float   waitTimer       = 0f;
    private bool    waiting         = false;
    private bool    committedToCrossing = false;
    private Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        waypoints = new Transform[]
        {
            waypointA,
            crosswalkEntry,
            crosswalkExit,
            waypointB
        };

        // Spread pedestrians across the path
        currentWaypoint = Mathf.Clamp(startWaypointIndex, 0, waypoints.Length - 1);
        transform.position = waypoints[currentWaypoint].position;

        // If starting in the second half, walk backward
        if (currentWaypoint > waypoints.Length / 2)
            goingForward = false;

        waitTimer = Random.Range(0f, 8f);
        waiting   = true;
    }

    void Update()
    {
        if (waypoints[currentWaypoint] == null) return;

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            SetWalking(false);
            if (waitTimer <= 0f)
                waiting = false;
            return;
        }

        // --- TRAFFIC LIGHT GATE ---
        if (trafficLight != null && IsAtCurbWaitingToEnter() && !committedToCrossing)
        {
            if (!trafficLight.PedestriansCanWalk)
            {
                SetWalking(false);
                return;
            }
            else
            {
                committedToCrossing = true;
            }
        }

        Vector3 target    = waypoints[currentWaypoint].position;
        Vector3 direction = (target - transform.position);
        direction.y = 0f;

        if (direction.magnitude > 0.2f)
        {
            transform.position += direction.normalized * walkSpeed * Time.deltaTime;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction.normalized),
                10f * Time.deltaTime
            );

            SetWalking(true);

            float x = transform.position.x;
            isCrossing = (x > -12f && x < -5f);
        }
        else
        {
            isCrossing = false;
            SetWalking(false);

            // Reset crossing commitment once they reach the other side
            if (committedToCrossing)
            {
                bool justFinishedCrossing =
                    (goingForward  && currentWaypoint == 2) ||
                    (!goingForward && currentWaypoint == 1);

                if (justFinishedCrossing)
                    committedToCrossing = false;
            }

            bool isEndpoint = (currentWaypoint == 0 ||
                               currentWaypoint == waypoints.Length - 1);
            waitTimer = isEndpoint ? waitTime : 0.2f;
            waiting   = true;

            if (goingForward)
            {
                currentWaypoint++;
                if (currentWaypoint >= waypoints.Length)
                {
                    currentWaypoint = waypoints.Length - 2;
                    goingForward    = false;
                }
            }
            else
            {
                currentWaypoint--;
                if (currentWaypoint < 0)
                {
                    currentWaypoint = 1;
                    goingForward    = true;
                }
            }
        }
    }

    bool IsAtCurbWaitingToEnter()
    {
        if (goingForward && currentWaypoint == 2) return true;
        if (!goingForward && currentWaypoint == 1) return true;
        return false;
    }

    void SetWalking(bool isWalking)
    {
        if (animator != null)
            animator.SetBool("Walking", isWalking);
    }
}