# Spatio SDK Development Guide

- **Single Source of Truth:** All package code, manifests, assembly definitions, tests, documentation, and samples live exclusively in `SpatioSDK/Distribution/UPM/<package-id>/`.
- **No Duplicate Copies:** Do not copy package scripts into `Assets/` or maintain secondary editable copies outside `Distribution/UPM/`.
- **Assembly Discipline:**
  - Keep Runtime assemblies free of `UnityEditor` references.
  - Restrict Editor assemblies to the `Editor` platform.
  - Keep optional third-party XR/UI integration assemblies isolated until those integrations are implemented.
