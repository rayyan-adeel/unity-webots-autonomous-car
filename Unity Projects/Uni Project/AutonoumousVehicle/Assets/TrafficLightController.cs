using UnityEngine;

public class TrafficLightController : MonoBehaviour
{
    public enum LightState { Red, Green, Yellow }

    [Header("Cycle Timing (seconds)")]
    public float greenDuration  = 8f;
    public float yellowDuration = 2f;
    public float redDuration    = 6f;

    [Header("Car Signal Bulbs (assign quad/sphere GameObjects)")]
    public GameObject[] redBulbs;
    public GameObject[] yellowBulbs;
    public GameObject[] greenBulbs;

    [Header("Pedestrian Signal Bulbs (optional)")]
    public GameObject[] pedWalkBulbs;   // lit when cars are RED
    public GameObject[] pedStopBulbs;   // lit when cars are GREEN or YELLOW

    [Header("Bulb Materials (emissive)")]
    public Material redOnMaterial;
    public Material yellowOnMaterial;
    public Material greenOnMaterial;
    public Material offMaterial;

    [Header("Debug")]
    public LightState currentState = LightState.Green;
    public float stateTimer = 0f;

    // Public API for other scripts
    public LightState CurrentState        => currentState;
    public bool CarsMustStop              => currentState == LightState.Red;
    public bool CarsShouldSlow            => currentState == LightState.Yellow;
    public bool CarsCanGo                 => currentState == LightState.Green;
    public bool PedestriansCanWalk        => currentState == LightState.Red;

    void Start()
    {
        ApplyVisuals();
    }

    void Update()
    {
        stateTimer += Time.deltaTime;

        float duration = GetCurrentDuration();
        if (stateTimer >= duration)
        {
            AdvanceState();
        }
    }

    float GetCurrentDuration()
    {
        switch (currentState)
        {
            case LightState.Green:  return greenDuration;
            case LightState.Yellow: return yellowDuration;
            case LightState.Red:    return redDuration;
            default:                return 5f;
        }
    }

    void AdvanceState()
    {
        switch (currentState)
        {
            case LightState.Green:  currentState = LightState.Yellow; break;
            case LightState.Yellow: currentState = LightState.Red;    break;
            case LightState.Red:    currentState = LightState.Green;  break;
        }

        stateTimer = 0f;
        ApplyVisuals();
        Debug.Log($"[TrafficLight] State -> {currentState}");
    }

    void ApplyVisuals()
    {
        // Car signals
        SetBulbs(redBulbs,    currentState == LightState.Red,    redOnMaterial);
        SetBulbs(yellowBulbs, currentState == LightState.Yellow, yellowOnMaterial);
        SetBulbs(greenBulbs,  currentState == LightState.Green,  greenOnMaterial);

        // Pedestrian signals (inverse of car signals)
        SetBulbs(pedWalkBulbs, PedestriansCanWalk,  greenOnMaterial);
        SetBulbs(pedStopBulbs, !PedestriansCanWalk, redOnMaterial);
    }

    void SetBulbs(GameObject[] bulbs, bool on, Material onMat)
    {
        if (bulbs == null) return;

        foreach (var bulb in bulbs)
        {
            if (bulb == null) continue;

            var renderer = bulb.GetComponent<Renderer>();
            if (renderer == null) continue;

            renderer.material = on ? onMat : offMaterial;
        }
    }

    // Right-click the component in the Inspector to test states manually
    [ContextMenu("Force Red")]
    void ForceRed()    { currentState = LightState.Red;    stateTimer = 0f; ApplyVisuals(); }
    [ContextMenu("Force Yellow")]
    void ForceYellow() { currentState = LightState.Yellow; stateTimer = 0f; ApplyVisuals(); }
    [ContextMenu("Force Green")]
    void ForceGreen()  { currentState = LightState.Green;  stateTimer = 0f; ApplyVisuals(); }
}