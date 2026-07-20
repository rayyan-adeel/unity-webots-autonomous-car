using UnityEngine;

public class TrafficStopZone : MonoBehaviour
{
    public TrafficLightController trafficLight;

    void Start()
    {
        // Make sure this object has a trigger collider
        var col = GetComponent<BoxCollider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Car")) return;

        var driver = other.GetComponent<AutonomousDriver>();
        if (driver != null)
            driver.EnterStopZone();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Car")) return;

        var driver = other.GetComponent<AutonomousDriver>();
        if (driver != null)
            driver.ExitStopZone();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawCube(transform.position, transform.localScale);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, transform.localScale);
    }
}