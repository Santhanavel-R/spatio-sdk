# Spatio SDK Architecture

## Package Responsibilities

- **`com.spatio.core` (Spatio Core):** Shared foundation (common infrastructure, utilities, interfaces, configuration, and lifecycle abstractions). Has no Spatio or vendor-specific VR dependencies.
- **`com.spatio.interact` (Spatio Interact):** Independent interaction SDK with framework-independent interfaces and optional XR adapters. Depends on `com.spatio.core`.
- **`com.spatio.ui` (Spatio UI):** Independent UI SDK supporting UGUI, UI Toolkit, and World Space UI. Depends on `com.spatio.core`.
- **`com.spatio.complete` (Spatio Complete):** Aggregator package depending on `com.spatio.interact` and `com.spatio.ui` (receiving `com.spatio.core` transitively). Contains no duplicate source code or runtime assemblies.

## Assembly Boundaries

- `Spatio.Core.Runtime` (Runtime, no `UnityEditor`)
- `Spatio.Core.Editor` (Editor only, references `Spatio.Core.Runtime`)
- `Spatio.Interact.Runtime` (Runtime, references `Spatio.Core.Runtime`)
- `Spatio.Interact.Editor` (Editor only, references `Spatio.Core.Runtime`, `Spatio.Core.Editor`, `Spatio.Interact.Runtime`)
- `Spatio.UI.Runtime` (Runtime, references `Spatio.Core.Runtime`)
- `Spatio.UI.Editor` (Editor only, references `Spatio.Core.Runtime`, `Spatio.Core.Editor`, `Spatio.UI.Runtime`)
