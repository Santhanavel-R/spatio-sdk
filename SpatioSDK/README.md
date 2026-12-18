# SpatioSDK Workspace

This directory is the centralized workspace for developing and distributing the Spatio SDK suite as independent Unity Package Manager (UPM) packages.

## Directory Structure

- `Distribution/UPM/` — Single source of truth for all distributable UPM packages:
  - `com.spatio.highlight` (**Spatio Highlight**)
  - `com.spatio.interact` (**Spatio Interact**)
  - `com.spatio.ui` (**Spatio UI**)
- `Documentation/` — Workspace-level documentation:
  - `Architecture/` — Package and assembly dependency architecture.
  - `Installation/` — Local and Git-based UPM installation guides.
  - `Development/` — Development conventions and workflow.

## Package Structure

Both packages are completely independent with no cross-package dependencies:

```text
SpatioSDK/Distribution/UPM/
├── com.spatio.highlight
├── com.spatio.interact
└── com.spatio.ui
```
