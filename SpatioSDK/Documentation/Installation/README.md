# Installing Spatio SDK via Unity Package Manager (Git URL)

Minimum Unity version: `6000.0` (tested on `6000.6.0f1`).

Developers install Spatio SDK packages directly in Unity using **Window > Package Manager > + > Install package from git URL...** without cloning the repository or copying files manually.

---

## Direct Git Installation URLs

| Product | Package ID | Git Installation URL |
| :--- | :--- | :--- |
| **Spatio Highlight** | `com.spatio.highlight` | `https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.highlight` |
| **Spatio Interact** | `com.spatio.interact` | `https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact` |
| **Spatio UI** | `com.spatio.ui` | `https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.ui` |

> **SSH Alternative:** If your team uses SSH authentication instead of HTTPS, replace `https://github.com/` with `git@github.com:` (for example, `git@github.com:Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact`).

---

## Independent Installation

Both `com.spatio.interact` and `com.spatio.ui` are standalone packages with no dependencies. You can install either one on its own or both together.

### `Packages/manifest.json` Example

```json
{
  "dependencies": {
    "com.spatio.highlight": "https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.highlight",
    "com.spatio.interact": "https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact",
    "com.spatio.ui": "https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.ui"
  }
}
```

---

## Version-Specific Installation (Git Tags)

To pin a specific release, append `#<tag>` to the end of each Git URL (for example, `#spatio-v0.1.0`):

```text
https://github.com/Santhanavel-R/spatio-sdk.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact#spatio-v0.1.0
```

Packages use semantic versioning (`0.1.0`, `0.2.0`, `1.0.0`) and can also target package-specific tags if released independently.

---

## Requirements

1. **Git Installed:** `git` must be installed and available on the system `PATH`.
2. **Private Repository Access (if applicable):** If the repository is private, ensure Git Credential Manager (HTTPS) or your SSH key is configured with at least **Read** access. Never embed Personal Access Tokens (PATs) or passwords in Git URLs or `Packages/manifest.json`.
