# 🚗 Autonomous Vehicle Simulation (Unity)

An autonomous-driving simulation built in **Unity 6 (C#)**, in which a self-driving car navigates a city road while handling cone obstacles, a pedestrian crosswalk, a full traffic-light system, and oncoming NPC traffic. Originally prototyped as a **Webots + Python** controller and re-implemented from the ground up in Unity/C#.

> University project (multi-phase assignment) and my first Unity project — built by designing each subsystem from scratch rather than using a driving-sim template.

---

## What the simulation does

The autonomous car (`CarRobotMuscle`) drives itself down a road and reacts to a live city environment:

- 🚦 **Obeys traffic lights** — stops on red, proceeds on green.
- 🚸 **Yields to pedestrians** at a crosswalk.
- 🚗 **Shares the road with oncoming traffic** that follows the same rules.
- 🚧 Navigates a course laid out with **cone obstacles**.
- 📊 Reports live **speed and signal state** on an on-screen HUD.

## Features & subsystems

| System | Script | What it does |
|---|---|---|
| Traffic lights | `TrafficLightController.cs` | Runs the Red → Yellow → Green cycle; drives **emissive sphere bulbs** on physical light-pole meshes so the signal is visible in-scene. |
| Autonomous driver | `AutonomousDriver.cs` | Sensor loop that steers/drives the car and makes it respect signals and obstacles. |
| Signal detection | `TrafficStopZone.cs` | **Trigger-based** stop zones — the car reacts to entering a volume near a light, rather than relying on brittle distance math. |
| Pedestrians | `PedestrianController.cs` | Pedestrians cross only when the signal permits; a `committedToCrossing` flag stops them freezing mid-road if the light changes. |
| Oncoming traffic | `OncomingCar.cs` + `OncomingCarSpawner.cs` | Spawns sedans on an interval that drive the opposite direction, obey the **same** `TrafficLightController`, use raycasts to avoid rear-ending the car ahead, and despawn once off-map. |
| HUD | `VehicleHUD.cs` | Displays live speed and the current traffic-signal state. |

## How it works

The car's perception is **zone-based**: trigger volumes act as intermediaries — the car responds to *entering a `TrafficStopZone`* rather than directly raycasting for pedestrians or lights. This keeps the decision logic simple and reliable. Movement is driven through `Rigidbody.MovePosition()` inside `FixedUpdate()`.

```
        TrafficLightController  -----> emissive bulbs (visual)
                 |  (signal state)
                 v
  +-- TrafficStopZone (trigger) --+
  |                               |
  v                               v
AutonomousDriver            OncomingCarSpawner --> OncomingCar (raycast-follow)
  |                               |
  +------> HUD (speed + signal) <-+
        PedestrianController (signal-gated crossing)
```

## Engineering challenges solved

The interesting part of this project was debugging emergent physics/timing issues:

- **Speedometer read 0.0** - `rb.MovePosition()` moves the body but does **not** update `rb.linearVelocity`, so reading velocity gave zero. Fixed by measuring speed from the **position delta per `FixedUpdate()`**.
- **HUD speed flickered** - `Update()` and `FixedUpdate()` run at different rates, so sampling speed in the render loop was noisy. Fixed by **measuring in `FixedUpdate()` and smoothing/displaying in `Update()`**.
- **Car ran red lights** - the early-return in the sensor routine didn't stop `MovePosition()` from executing afterward, so the car kept rolling. Fixed with a **`shouldHoldStill` flag** checked in `FixedUpdate()` before `MoveForward()`.
- **Car froze mid-crosswalk** - if the light changed while the car was already in the intersection, it stopped dead. Fixed with a **`commitToCrossLineX` threshold** so that once committed, the car clears the intersection instead of halting.

## Tech stack

`Unity 6` · `C#` · `Rigidbody physics` · trigger-based detection · `Synty PolygonCity` environment assets

**Origin:** re-implemented from an earlier **Webots (Python)** controller.

## Assets & licensing

The city environment uses the **Synty PolygonCity** asset pack, which is a paid third-party asset and is **not** included in this repository. To run the project, import PolygonCity from the Unity Asset Store into the project yourself. My own code (the scripts above) is released under the [MIT License](LICENSE).

## Running it

```
1. Open the project in Unity 6.
2. Import the Synty PolygonCity asset pack from the Asset Store.
3. Open the main scene and press Play.
```

## Roadmap

- **Camera-based perception** - replacing zone-based detection with camera-driven lane and object detection. Deliberately deferred to keep the simulation stable for the project presentation.

## License

MIT (my scripts) - see [LICENSE](LICENSE). Third-party assets retain their own licenses.
