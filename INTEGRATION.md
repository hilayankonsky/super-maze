# Milestone 9 – Google Mobile Ads Integration

## Plugin Version and Environment

| Component | Version / Configuration |
|---|---|
| Unity Editor | 6000.6.7f1 |
| Google Mobile Ads Unity Plugin | 11.8.0 |
| Package ID | `com.google.ads.mobile` |
| Package Registry | OpenUPM |
| Google Mobile Ads Android SDK | 25.6.0 |
| User Messaging Platform | 4.0.0 |
| Target Platform | Android |
| Minimum Android SDK | 29 |
| Target Android SDK | 36 |

## Integration Steps

1. Configured OpenUPM as a scoped registry in Unity Package Manager using `https://package.openupm.com` and the `com.google` scope.
2. Installed Google Mobile Ads Unity Plugin and pinned version `11.8.0` in `Packages/manifest.json`.
3. Configured the Android application to use Google's sample AdMob application ID.
4. Switched the active build platform to Android.
5. Resolved Android dependencies using External Dependency Manager.
6. Configured the Gradle templates, AndroidX, and Jetifier settings.
7. Implemented the `IAdsService` interface to separate advertisement functionality from gameplay logic.
8. Implemented `AdMobAdsService` for Android and `DummyAdsService` for Unity Editor testing.
9. Registered the appropriate ads service in `Bootstrap`.
10. Integrated optional rewarded advertisement placements into the game.
11. Configured the level completion placement to grant 25 coins through the reward callback, with a maximum of one reward per completion.
12. Successfully completed an Android build after resolving the SDK dependencies.
13. Reviewed the merged Android manifest and documented the additional permissions and SDK components in `PERMISSIONS.md`.

## AI-Assisted Troubleshooting

### Issue

During integration, AI-assisted troubleshooting initially focused on installing CocoaPods and resolving iOS dependencies on macOS.

This approach resulted in Ruby installation permission errors and was unnecessary for the Android-focused milestone.

### Correction

We stopped troubleshooting the iOS dependency installation, switched the active build platform to Android, and resolved the Android dependencies instead.

Google's official integration guide separates the platform-specific requirements under the Prerequisites section:

> To deploy to Android

The Android requirements concern Android API levels rather than iOS dependency management.

Official documentation:

[Google Mobile Ads Unity Plugin – Prerequisites](https://developers.google.com/admob/unity/quick-start#prerequisites)

After applying the Android-specific configuration, the Android build completed successfully.

### Lesson Learned

SDK integration instructions must be evaluated against the actual target platform. AI-generated troubleshooting suggestions should be checked against official documentation before applying unnecessary system-level changes.

## Verification

The following checks were completed during integration:

- Plugin version pinned in `Packages/manifest.json`.
- Android dependencies resolved.
- Android build completed successfully during integration.
- Google's sample application ID verified in the merged Android manifest.
- Rewarded advertisement availability tested using the Editor implementation.
- Reward callback and duplicate reward prevention tested in the level completion placement.
- Reward persistence verified in the Unity Editor.
- Android permissions and SDK manifest components documented.

Final Android device testing, verification of the rewarded test ad unit ID in code, and clean-pull build verification are required before submission.

## Related Documentation

- [README.md](README.md)
- [PERMISSIONS.md](PERMISSIONS.md)
- [DECISIONS.md](DECISIONS.md)
- [Package Manifest](SuperMaze/Packages/manifest.json)
- [Package Lock](SuperMaze/Packages/packages-lock.json)

## Contributors

Hila and Lior