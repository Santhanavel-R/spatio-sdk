# Spatio Rotate Interaction

`RotateInteractable` + `RotateInteractionDriver` provide a unified, command-driven rotation system built on Meta's `Grabbable` and `OneGrabRotateTransformer`.

---

## Interaction Modes

### 1. State-Based Mode (`RotationBehaviorMode.StateBased`)
For objects with two defined rotational states: **levers, doors, gates, hinged lids, and switches**.
- Starts non-interactable (`IsInteractable == false`).
- Call `Open()` to enable grabbing and show the `Open Highlight` (and optional UI instruction). Reaching `Open Angle` within `Tolerance` snaps to the exact angle, fires `OnOpened` once, disables interaction, and hides highlights/UI.
- Call `Close()` to enable grabbing and show the `Close Highlight`. Reaching `Closed Angle` snaps to the exact angle, fires `OnClosed` once, disables interaction, and hides highlights/UI.

### 2. Continuous Mode (`RotationBehaviorMode.Continuous`)
For multi-turn rotary controls: **valves, bottle caps, knobs, and wheels**.
- Uses one shared `Rotation Count` for both `Open()` and `Close()` (`RequiredAngle = RotationCount * 360°`).
- `Open()` enforces `Rotation Direction`; `Close()` enforces the opposite direction.
- **Net directed progress:** Rotating in the requested direction increases `RotationProgress` (`0..1`) and `CurrentRotationCount`; rotating backwards reduces net progress without falsely completing.
- **Arrow & UI:** `Direction Arrow` activates on `Open()`/`Close()`, hides while grabbed, reappears on early release if incomplete, and hides permanently on completion or `CancelInteraction()`.
- **Early release & repeated commands:** Progress is preserved on early release and on repeated `Open()`/`Close()` calls. Switching from `Open()` to `Close()` anchors progress at the current physical rotation without snapping.

---

## Public API & Events

- `Open()` / `Close()` — Activate the Open or Close operation (idempotent if already active).
- `CancelInteraction()` — Stops the active operation and hides visuals while preserving current physical rotation.
- `ResetInteraction()` — Restores initial rotation/state, resets progress, and hides visuals.
- Properties: `IsInteractable`, `IsMoving`, `IsOpen`, `RotationProgress`, `CurrentRotationCount`, `RequiredRotationCount`.
- Events: `OnOpened`, `OnClosed`, `OnRotationProgressChanged`, `OnTargetReached`, `OnInteractionStarted`, `OnInteractionReleased`, `OnInteractionCancelled`.

---

## C# Usage Examples

### State-Based (Door / Lever)
```csharp
using Spatio.Interact;
using UnityEngine;

public class DoorController : MonoBehaviour
{
    [SerializeField] private RotateInteractable door;

    public void OpenDoor() => door.Open();
    public void CloseDoor() => door.Close();
}
```

### Continuous (Valve / Bottle Cap)
```csharp
using Spatio.Interact;
using UnityEngine;

public class ValveController : MonoBehaviour
{
    [SerializeField] private RotateInteractable valve;

    public void StartOpening() => valve.Open();
    public void StartClosing() => valve.Close();
}
```
