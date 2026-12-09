# Migrating to AdGem Unity 2.0

Version 2.0 moves onto AdGem Android SDK 6.1.0 and AdGem iOS SDK 3.6.0.

## Initialization is now explicit

`AdGem.Initialize` has to run before anything else — there is no automatic initialization on either
platform any more.

```csharp
AdGem.Initialize(new AdGemConfig("your-app-id"));
```

`ShowOfferwall()` called after `Initialize()` but before `SetPlayerMetaData()` reports
`AdGemErrorType.NotReady`. That failure used to be silent on Android, so you may start seeing one
that was always there.

## The App ID is set in code

**`Window > AdGem` and the `AdGemSettings` asset are gone**, because neither native SDK reads the
App ID from the built project any more. Pass it to `AdGemConfig` instead — note it is a **string**
now, not an integer — and delete `Assets/Resources/AdGem/AdGemSettings.asset` from your project.

## Callbacks are replaced by `AdGem.Events`

`AdGem.OfferwallCallback` and `OfferwallDelegate` are gone. Listen on `AdGem.Events` instead, which
follows the event model both native SDKs are moving to:

| 1.x (`AdGem.OfferwallCallback`) | 2.0 (`AdGem.Events`) |
|---|---|
| `OnLoadingStarted` | Removed. Use `OnOpened`. |
| `OnLoadingFinished` | Removed. |
| `OnLoadingFailed` | `OnFailed`, carrying an `AdGemError` |
| `OnRewardReceived(int amount)` | `OnRewardReceived(AdGemReward reward)`; the amount is `reward.Amount` |
| `OnClosed` | `OnClosed` |
| — | `OnOpened`: the wall is in front of the player |
| — | `OnSessionFailed`: the SDK could not reach AdGem and stopped retrying |

```csharp
AdGem.Events.OnFailed.AddListener(error =>
{
    Debug.LogError($"{error.Type}: {error.Message}");
});
AdGem.Events.OnRewardReceived.AddListener(reward =>
{
    GrantCurrency(reward.Amount);
});
```

`AdGemErrorType` is `NotInitialized`, `NotReady`, `OfferwallUnavailable`, `Internal` or
`SessionFailed`. Branch on `Type`; treat `Message` as log text.

Besides the amount, `AdGemReward` carries the campaign ID, the player ID and the reward's signature,
which is what to match a server postback against, and `Source`, which says whether the offer wall or
the SDK's completion check delivered it.

## `createdAt` is converted to UTC

`PlayerMetadata.createdAt` is now converted to UTC before it is sent. Previously the local
wall-clock time was recorded as though it were already UTC. No code change is needed, but reported
creation times will shift by the device's offset and will not match values recorded by 1.x.

## Other changes

- **`AdGem.Close()`** is new: it tears the SDK down and dismisses the offer wall, raising
  `OnClosed` if it was showing. Afterwards both `Initialize` and `SetPlayerMetaData` have to be
  called again. Listeners on `AdGem.Events` stay registered.
- **Rewards can arrive after `OnClosed`.** The SDK keeps checking for completions for a while after
  the wall is dismissed, so do not tear down your reward handling on close.
- **Re-initializing with a different App ID clears the player**, so call `SetPlayerMetaData` again.
- **Player ID is limited to 256 characters**, down from 65535. A longer one is rejected and the
  whole `SetPlayerMetaData` call is dropped.
- **Out-of-range values are logged, not thrown.** An `age` of 150 used to raise an
  `AndroidJavaException` on Android and do nothing on iOS; both now log and leave the field unset.
- **`PlayerMetadata.iapTotalUsd` is a `double`.** Existing `float` values still compile.
- **The `State` enum is removed.** Nothing produced or consumed it.
- **Android `minSdkVersion` is now 23.** A lower value fails the manifest merge.
- **Unity 2021.3 or newer is required.**
- **iOS builds need Xcode 26 or newer**, which the iOS SDK's Swift package requires.

## Native dependencies no longer need the External Dependency Manager

The package now adds the AdGem Android SDK to the generated Gradle project and the AdGem iOS SDK to
the generated Xcode project as a Swift Package, so the External Dependency Manager for Unity is no
longer needed for AdGem. If you keep it for other packages, re-run its resolution and make sure your
`Podfile` no longer lists the `AdGem` pod; keeping it links two copies of the SDK.

## Tracking on iOS

The iOS SDK reads the advertising identifier only when tracking is already authorized, and never
presents the prompt itself. For IDFA attribution, add `NSUserTrackingUsageDescription` to your
`Info.plist` and call `ATTrackingManager.requestTrackingAuthorization` yourself — the package does
not inject a purpose string on your behalf.
