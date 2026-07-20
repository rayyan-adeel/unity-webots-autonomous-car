using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class VehicleHUD : MonoBehaviour
{
    [Header("References")]
    public AutonomousDriver driver;
    public CrosswalkZone crosswalkZone;
    public TrafficLightController trafficLight;

    [Header("Status UI")]
    public TMP_Text titleText;
    public TMP_Text statusText;
    public TMP_Text speedText;
    public TMP_Text crosswalkText;
    public TMP_Text trafficLightText;

    [Header("Sensor UI")]
    public Image sensorLeft;
    public Image sensorCenter;
    public Image sensorRight;

    [Header("Event Log")]
    public Transform logContainer;
    public TMP_Text logEntryPrefab;
    public int maxLogEntries = 8;

    [Header("Colors")]
    public Color colorClear    = new Color(0f, 1f, 0f, 0.5f);
    public Color colorDetected = new Color(1f, 0f, 0f, 0.9f);
    public Color colorWarning  = new Color(1f, 0.5f, 0f, 0.9f);
    public Color colorGo       = new Color(0f, 1f, 0f, 0.9f);

    [Header("Speed Smoothing")]
    public float speedSmoothFactor = 5f; // higher = snappier, lower = smoother

    private List<TMP_Text> logEntries = new List<TMP_Text>();
    private string lastState = "";
    private LayerMask obstacleLayer;
    private TrafficLightController.LightState lastLightState;
    private bool hasLastLightState = false;

    private Vector3 lastFixedPosition;
    private float measuredSpeed = 0f;   // updated in FixedUpdate
    private float displayedSpeed = 0f;  // smoothed value shown in HUD

    void Start()
    {
        if (driver != null)
            lastFixedPosition = driver.transform.position;

        // Get obstacle layer from driver via reflection
        var layerField = typeof(AutonomousDriver).GetField("obstacleLayer",
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Instance);
        if (layerField != null)
            obstacleLayer = (LayerMask)layerField.GetValue(driver);

        if (titleText != null)
            titleText.text = "AUTONOMOUS VEHICLE AI";

        if (sensorLeft   != null) sensorLeft.color   = colorClear;
        if (sensorCenter != null) sensorCenter.color = colorClear;
        if (sensorRight  != null) sensorRight.color  = colorClear;

        if (trafficLight != null)
        {
            lastLightState    = trafficLight.CurrentState;
            hasLastLightState = true;
        }

        AddLog("System initialized.");
        AddLog("Following lane...");
    }

    void FixedUpdate()
    {
        // Measure speed in physics tick — this matches when the car actually moves
        if (driver == null) return;

        Vector3 currentPos = driver.transform.position;
        Vector3 delta = currentPos - lastFixedPosition;
        delta.y = 0f; // ignore vertical movement

        measuredSpeed = delta.magnitude / Time.fixedDeltaTime;
        lastFixedPosition = currentPos;
    }

    void Update()
    {
        if (driver == null) return;

        UpdateSpeed();
        UpdateStatus();
        UpdateSensors();
        UpdateCrosswalk();
        UpdateTrafficLight();
    }

    void UpdateSpeed()
    {
        // Smooth the measured value so any tick-to-tick noise is invisible
        displayedSpeed = Mathf.Lerp(displayedSpeed, measuredSpeed, speedSmoothFactor * Time.deltaTime);

        if (speedText != null)
            speedText.text = $"Speed: {displayedSpeed:F1} m/s";
    }

    void UpdateStatus()
    {
        string currentState = GetStateString();

        if (statusText != null)
            statusText.text = $"Status: {currentState}";

        if (currentState != lastState)
        {
            AddLog(currentState);
            lastState = currentState;
        }
    }

    string GetStateString()
    {
        var stateField = typeof(AutonomousDriver).GetField("state",
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);

        if (stateField == null) return "Unknown";

        string stateValue = stateField.GetValue(driver).ToString();

        switch (stateValue)
        {
            case "FollowLane":  return "Following Lane";
            case "Swerving":    return "OBSTACLE DETECTED!";
            case "Recovering":  return "Recovering to Lane";
            case "Stopped":     return "COURSE COMPLETE!";
            default:            return stateValue;
        }
    }

    void UpdateSensors()
    {
        Vector3 origin = driver.transform.position + Vector3.up * 0.5f
                         + Vector3.right * 2f;

        bool hitLeft   = Physics.Raycast(origin,
                             new Vector3(1f, 0f,  0.5f).normalized,
                             6f, obstacleLayer);
        bool hitCenter = Physics.Raycast(origin,
                             Vector3.right,
                             6f, obstacleLayer);
        bool hitRight  = Physics.Raycast(origin,
                             new Vector3(1f, 0f, -0.5f).normalized,
                             6f, obstacleLayer);

        if (sensorLeft   != null)
            sensorLeft.color   = hitLeft   ? colorDetected : colorClear;
        if (sensorCenter != null)
            sensorCenter.color = hitCenter ? colorDetected : colorClear;
        if (sensorRight  != null)
            sensorRight.color  = hitRight  ? colorDetected : colorClear;
    }

    void UpdateCrosswalk()
    {
        if (crosswalkZone == null || crosswalkText == null) return;

        if (crosswalkZone.PedestriansAreCrossing)
        {
            crosswalkText.text  = "PEDESTRIANS CROSSING!";
            crosswalkText.color = colorDetected;
        }
        else
        {
            crosswalkText.text  = "Crosswalk: Clear";
            crosswalkText.color = colorClear;
        }
    }

    void UpdateTrafficLight()
    {
        if (trafficLight == null || trafficLightText == null) return;

        switch (trafficLight.CurrentState)
        {
            case TrafficLightController.LightState.Red:
                trafficLightText.text  = "Signal: RED - STOP";
                trafficLightText.color = colorDetected;
                break;
            case TrafficLightController.LightState.Yellow:
                trafficLightText.text  = "Signal: YELLOW - SLOW";
                trafficLightText.color = colorWarning;
                break;
            case TrafficLightController.LightState.Green:
                trafficLightText.text  = "Signal: GREEN - GO";
                trafficLightText.color = colorGo;
                break;
        }

        if (!hasLastLightState)
        {
            lastLightState    = trafficLight.CurrentState;
            hasLastLightState = true;
        }
        else if (trafficLight.CurrentState != lastLightState)
        {
            AddLog($"Signal turned {trafficLight.CurrentState.ToString().ToUpper()}");
            lastLightState = trafficLight.CurrentState;
        }
    }

    public void AddLog(string message)
    {
        if (logContainer == null || logEntryPrefab == null) return;

        TMP_Text entry = Instantiate(logEntryPrefab, logContainer);
        string timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        entry.text = $"[{timestamp}] {message}";
        logEntries.Add(entry);

        if (logEntries.Count > maxLogEntries)
        {
            Destroy(logEntries[0].gameObject);
            logEntries.RemoveAt(0);
        }
    }
}