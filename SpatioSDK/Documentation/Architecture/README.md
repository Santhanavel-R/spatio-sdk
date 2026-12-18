# Spatio SDK Architecture

## Package Responsibilities

- **`com.spatio.highlight` (Spatio Highlight):** Standalone object highlighting, outline, glow, and visual feedback SDK. Has no Spatio package dependencies.
- **`com.spatio.interact` (Spatio Interact):** Independent interaction SDK with framework-independent interfaces and optional XR adapters. Has no Spatio package dependencies (automatically enables `HIGHLIGHT_PLUS` integration if `com.spatio.highlight` is installed).
- **`com.spatio.ui` (Spatio UI):** Independent UI SDK supporting UGUI, UI Toolkit, and World Space UI. Has no Spatio package dependencies.

## Assembly Boundaries

- `HighlightPlus.Runtime` (Runtime, no `UnityEditor`)
- `HighlightPlus.Editor` (Editor only, references `HighlightPlus.Runtime`)
- `Spatio.Interact.Runtime` (Runtime, no `UnityEditor`)
- `Spatio.Interact.Editor` (Editor only, references `Spatio.Interact.Runtime`)
- `Spatio.UI.Runtime` (Runtime, no `UnityEditor`)
- `Spatio.UI.Editor` (Editor only, references `Spatio.UI.Runtime`)
