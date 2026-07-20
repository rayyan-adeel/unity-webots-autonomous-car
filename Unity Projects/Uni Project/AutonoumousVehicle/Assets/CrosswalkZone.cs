using UnityEngine;

public class CrosswalkZone : MonoBehaviour
{
    public bool PedestriansAreCrossing { get; private set; }
    private int pedestrianCount = 0;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Trigger entered by: " + other.gameObject.name +
                  " | Tag: " + other.tag);

        if (!other.CompareTag("Pedestrian")) return;

        pedestrianCount++;
        PedestriansAreCrossing = true;
        Debug.Log("PEDESTRIAN IN CROSSWALK! Count: " + pedestrianCount);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Pedestrian")) return;

        pedestrianCount = Mathf.Max(0, pedestrianCount - 1);
        if (pedestrianCount == 0)
        {
            PedestriansAreCrossing = false;
            Debug.Log("Crosswalk clear!");
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Pedestrian")) return;

        if (!PedestriansAreCrossing)
        {
            PedestriansAreCrossing = true;
            Debug.Log("PEDESTRIAN DETECTED via Stay!");
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawCube(transform.position, transform.localScale);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, transform.localScale);
    }
}