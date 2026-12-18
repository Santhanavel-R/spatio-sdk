# SpatioSDK Workspace

This directory is the centralized workspace for developing and distributing the Spatio SDK suite as independent Unity Package Manager (UPM) packages.

## Directory Structure

- `Distribution/UPM/` — Single source of truth for all distributable UPM packages:
  - `com.spatio.core` (**Spatio Core**)
  - `com.spatio.interact` (**Spatio Interact**)
  - `com.spatio.ui` (**Spatio UI**)
  - `com.spatio.complete` (**Spatio Complete**)
- `Documentation/` — Workspace-level documentation:
  - `Architecture/` — Package and assembly dependency architecture.
  - `Installation/` — Local and Git-based UPM installation guides.
  - `Development/` — Development conventions and workflow.

## Dependency Graph

```text
com.spatio.complete
├── com.spatio.interact ──► com.spatio.core
└── com.spatio.ui       ──► com.spatio.core
```
