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

## Milestone 9 – Google Mobile Ads SDK Permissions Audit

### Build Information

- Application ID: `com.supermazeteam.SuperMaze`
- Version: 1.0
- Minimum SDK: 29
- Target SDK: 36
- Build Type: Debug
- Google Mobile Ads Android SDK: 25.6.0

### Additional Permissions

Following the integration of the Google Mobile Ads SDK, the final merged Android manifest was reviewed again and compared with the Milestone 8 permission inventory.

Six additional permissions were identified:

| Permission | Source | Purpose |
|---|---|---|
| `com.google.android.gms.permission.AD_ID` | Google Mobile Ads API 25.6.0 | Access to the Android advertising identifier. |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | Google Mobile Ads API 25.6.0 | Access to advertising identifiers through Android AdServices. |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | Google Mobile Ads API 25.6.0 | Supports advertising attribution and measurement. |
| `android.permission.ACCESS_ADSERVICES_TOPICS` | Google Mobile Ads API 25.6.0 | Supports interest-based advertising through the Topics API. |
| `android.permission.WAKE_LOCK` | Google Play Services Measurement SDK API 20.1.2 | Supports background processing. |
| `android.permission.FOREGROUND_SERVICE` | AndroidX WorkManager 2.7.0 | Supports foreground service execution. |

The final merged Debug manifest contains 11 requested permissions.

The existing application-specific signature permission is now contributed by AndroidX Core 1.10.1 instead of 1.9.0.

The existing `INTERNET` and `ACCESS_NETWORK_STATE` permissions also support advertising functionality.

### Additional Manifest Components

The SDK and its dependencies introduce the following manifest entries.

| Component | Source | Purpose |
|---|---|---|
| `AdActivity` | Google Mobile Ads API | Displays advertisements. |
| `MobileAdsInitProvider` | Google Mobile Ads API | Initializes the advertising SDK. |
| `AdService` | Google Mobile Ads API | Supports internal advertising operations. |
| `OutOfContextTestingActivity` | Google Mobile Ads API | Supports SDK testing. |
| `NotificationHandlerActivity` | Google Mobile Ads API | Handles SDK notification interactions. |
| `HsdpShimActivity` | Google Play HSDP | Supports Google Play service integration. |
| `GoogleApiActivity` | Google Play Services Base | Supports Google API interactions. |
| `InitializationProvider` | AndroidX Startup | Initializes library dependencies. |
| `WorkManagerInitializer` | AndroidX WorkManager | Initializes background task management. |
| `EmojiCompatInitializer` | AndroidX Emoji2 | Initializes emoji compatibility. |
| `ProcessLifecycleInitializer` | AndroidX Lifecycle | Initializes process lifecycle monitoring. |
| `ProfileInstaller