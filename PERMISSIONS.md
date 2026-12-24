# Super Maze – Android Permissions Audit

## Overview

As part of Milestone 8, the final merged Android Manifest and Gradle manifest merger reports were reviewed to identify all declared permissions, their sources, and their purpose.

### Build Information

- Application ID: `com.supermazeteam.SuperMaze`
- Version: 1.0
- Minimum SDK: 29
- Target SDK: 36
- Build Type: Release

## Permission Inventory

| Permission | Source | Protection Level | Purpose |
|---|---|---|---|
| `android.permission.VIBRATE` | Unity | Normal | Supports vibration and gameplay feedback. |
| `android.permission.INTERNET` | Unity | Normal | Supports online services, including Authentication, Cloud Save, Remote Config, and Analytics. |
| `android.permission.ACCESS_NETWORK_STATE` | Unity | Normal | Allows checking network connectivity and supports offline behavior. |
| `android.permission.POST_NOTIFICATIONS` | Unity Mobile Notifications | Dangerous | Allows displaying notifications after user approval on Android 13 and above. |
| `com.supermazeteam.SuperMaze.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | AndroidX Core 1.9.0 | Signature | Supports secure registration of non-exported broadcast receivers. |

## Runtime Permissions

`POST_NOTIFICATIONS` is the only declared permission requiring runtime user approval on Android 13 and above.

The other permissions do not require a runtime permission dialog.

Notification permission denial should not prevent access to core gameplay.

## Least Privilege Review

The final merged manifest does not declare permissions for:

- Camera
- Microphone
- Location
- Contacts
- Shared external storage access
- Exact alarm scheduling

The declared permissions are consistent with the game's online services, vibration, notification functionality, and Android library security requirements.

No unnecessary permissions were identified during the manifest review.

## Verification

The audit was performed using the following generated Android build files:

- `AndroidManifest.xml` – Final merged manifest.
- `launcher-report.txt` – Application manifest merger report.
- `unity-report.txt` – Unity library manifest merger report.
- `notifications-report.txt` – Mobile Notifications manifest merger report.

## Conclusion

The final merged Android manifest contains five requested permissions, including one application-specific signature-level permission introduced by AndroidX.

The manifest review supports the principle of least privilege. Runtime behavior, including notification permission denial, requires separate device testing.