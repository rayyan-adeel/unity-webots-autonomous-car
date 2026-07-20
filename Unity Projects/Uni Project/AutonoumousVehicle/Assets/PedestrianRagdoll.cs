using UnityEngine;

public class PedestrianRagdoll : MonoBehaviour
{
    private Rigidbody[] ragdollBodies;
    private Collider[]  ragdollColliders;
    private Animator    animator;
    private PedestrianController pedestrianController;
    private bool isRagdolling = false;

    void Start()
    {
        animator             = GetComponent<Animator>();
        pedestrianController = GetComponent<PedestrianController>();

        // Get all rigidbodies and colliders in children (ragdoll parts)
        ragdollBodies    = GetComponentsInChildren<Rigidbody>();
        ragdollColliders = GetComponentsInChildren<Collider>();

        // Disable ragdoll by default
        SetRagdoll(false);
    }

    void SetRagdoll(bool enable)
    {
        foreach (Rigidbody rb in ragdollBodies)
        {
            // Skip the main rigidbody on the root
            if (rb == GetComponent<Rigidbody>()) continue;
            rb.isKinematic = !enable;
        }

        foreach (Collider col in ragdollColliders)
        {
            // Skip the main capsule collider on root
            if (col == GetComponent<Collider>()) continue;
            col.enabled = enable;
        }

        // Toggle animator and walking
        if (animator != null)
            animator.enabled = !enable;

        if (pedestrianController != null)
            pedestrianController.enabled = !enable;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isRagdolling) return;

        // Only react to car collision
        if (collision.gameObject.CompareTag("Car") ||
            collision.gameObject.name.Contains("CarRobot"))
        {
            isRagdolling = true;
            SetRagdoll(true);

            // Apply impact force in collision direction
            Vector3 impactForce = collision.relativeVelocity * 3f;
            foreach (Rigidbody rb in ragdollBodies)
            {
                if (rb == GetComponent<Rigidbody>()) continue;
                rb.AddForce(impactForce, ForceMode.Impulse);
            }

            Debug.Log("Pedestrian hit! Ragdoll activated!");
        }
    }
}