# Installing Spatio SDK via Unity Package Manager (Git URL)

Minimum Unity version: `6000.0` (tested on `6000.6.0f1`).

Developers install Spatio SDK packages directly in Unity using **Window > Package Manager > + > Install package from git URL...** without cloning the repository or copying files manually.

---

## Direct Git Installation URLs

| Product | Package ID | Git Installation URL |
| :--- | :--- | :--- |
| **Spatio Core** | `com.spatio.core` | `https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.core` |
| **Spatio Interact** | `com.spatio.interact` | `https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact` |
| **Spatio UI** | `com.spatio.ui` | `https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.ui` |
| **Spatio Complete** | `com.spatio.complete` | `https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.complete` |

> **SSH Alternative:** If your team uses SSH authentication instead of HTTPS, replace `https://github.com/` with `git@github.com:` (for example, `git@github.com:spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.core`).

---

## Dependency Installation Requirements

Unity Package Manager **does not** automatically fetch transitive dependencies that are referenced via Git URLs. You must install dependencies in order (or add all required entries to `Packages/manifest.json`):

- **To install Spatio Core only:**
  1. Install `com.spatio.core`
- **To install Spatio Interact:**
  1. Install `com.spatio.core`
  2. Install `com.spatio.interact`
- **To install Spatio UI:**
  1. Install `com.spatio.core`
  2. Install `com.spatio.ui`
- **To install Spatio Complete (All-in-One):**
  1. Install `com.spatio.core`
  2. Install `com.spatio.interact`
  3. Install `com.spatio.ui`
  4. Install `com.spatio.complete`

### `Packages/manifest.json` Example (Complete)

```json
{
  "dependencies": {
    "com.spatio.core": "https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.core",
    "com.spatio.interact": "https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.interact",
    "com.spatio.ui": "https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.ui",
    "com.spatio.complete": "https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.complete"
  }
}
```

---

## Version-Specific Installation (Git Tags)

To pin a specific release, append `#<tag>` to the end of each Git URL (for example, `#spatio-v0.1.0`):

```text
https://github.com/spatioxr/spatio-interaction-toolkit.git?path=/SpatioSDK/Distribution/UPM/com.spatio.core#spatio-v0.1.0
```

Packages use semantic versioning (`0.1.0`, `0.2.0`, `1.0.0`) and can also target package-specific tags if released independently.

---

## Private Repository Access & Authentication

`spatioxr/spatio-interaction-toolkit` is a **private** GitHub repository:

1. **GitHub Access:** The developer's GitHub account must have at least **Read** access to `spatioxr/spatio-interaction-toolkit`.
2. **Git Installed:** `git` must be installed and available on the system `PATH`.
3. **Authentication:**
   - **HTTPS (Recommended on Windows/macOS):** Sign in via **Git Credential Manager** (triggered automatically by Git on first fetch, or pre-authenticated in terminal/GitHub Desktop).
   - **SSH:** Add your SSH key to `ssh-agent` and register the public key on GitHub, then use `git@github.com:spatioxr/spatio-interaction-toolkit.git?path=...`.
4. **Security:** Never embed Personal Access Tokens (PATs) or passwords in Git URLs or `Packages/manifest.json`.
