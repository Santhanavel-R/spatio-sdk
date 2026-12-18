# Spatio SDK Architecture

## Package Responsibilities

- **`com.spatio.interact` (Spatio Interact):** Independent interaction SDK with framework-independent interfaces and optional XR adapters. Has no Spatio package dependencies.
- **`com.spatio.ui` (Spatio UI):** Independent UI SDK supporting UGUI, UI Toolkit, and World Space UI. Has no Spatio package dependencies.

## Assembly Boundaries

- `Spatio.Interact.Runtime` (Runtime, no `UnityEditor`)
- `Spatio.Interact.Editor` (Editor only, references `Spatio.Interact.Runtime`)
- `Spatio.UI.Runtime` (Runtime, no `UnityEditor`)
- `Spatio.UI.Editor` (Editor only, references `Spatio.UI.Runtime`)
