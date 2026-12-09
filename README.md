# AdGem Unity Package
The AdGem SDK for the Unity Package Manager.

## Requirements

- You must have an active [AdGem account](https://dashboard.adgem.com/register)
- You must add your App to your [account](https://dashboard.adgem.com/publisher/apps)
- The AdGem Unity SDK is compatible with apps built in **Unity 2021.3 and higher**

## Integration

### Install the AdGem Unity SDK

Install the AdGem Unity SDK package via the [Unity Package Manager using the following Git URL](https://docs.unity3d.com/Manual/upm-ui-giturl.html):

```
https://github.com/AdGem/adgem-sdk-unity-package.git#2.0.0
```

In the Editor, you can access the Package Manager window through the **Window > Package Manager** menu.

### Requirements

- Unity 2021.3 or newer
- iOS 15.0 or newer
- Xcode 26 or newer, to build for iOS
- Android minSdk 23 or newer

The AdGem Unity SDK declares its native dependencies itself during the build, so no additional setup
is required. On Android, `com.adgem:adgem-android` is added to the generated Gradle project and
resolved from Maven Central. On iOS, the [AdGem iOS SDK Swift Package](https://github.com/AdGem/ios-sdk-package)
is added to the generated Xcode project and resolved by Xcode.

## Usage

All communication with the AdGem Unity SDK happens via the `AdGem` class.

_Please note there is no need to store instance of AdGem globally. The SDK will cache its instance on a first call and will always return the same one for all subsequent calls to AdGem_

### Initialize the SDK

Call `AdGem.Initialize` once, as early as you can, with the App ID from your
[AdGem publisher dashboard](https://dashboard.adgem.com/publisher/apps). Nothing else works until
you do.

```csharp
AdGem.Initialize(new AdGemConfig("your-app-id"));
```

Upgrading from 1.x? See [MIGRATION.md](MIGRATION.md).

### Set the Player Id _(the unique identifier for a user)_

You need to set the [player_id](https://docs.adgem.com/publisher-support/unity-optional-parameters/) (a unique id for your user) parameter for each of your individual users.

```csharp
var metadata = new PlayerMetadata("playerID-123")
{
    gender = PlayerMetadata.Gender.MALE,
    age = Random.Range(12, 87),
    placement = Random.Range(1, 1195),
    createdAt = DateTime.Now,
    isPayer = true,
    iapTotalUsd = Random.Range(1.99f, 1267)
};

AdGem.SetPlayerMetaData(metadata);
```

The player can be set later than initialization — after login, for example.

### Listen for AdGem Events

The SDK reports what happens to the offer wall, and every reward, through `AdGem.Events`. Add your listeners before calling `AdGem.ShowOfferwall()`.

```csharp
var events = AdGem.Events;

events.OnOpened.AddListener(() =>
{
    // The offer wall is in front of the player. Pause audio, timers and gameplay.
});
events.OnClosed.AddListener(() =>
{
    // The offer wall is gone, whatever closed it. Resume the game.
});
events.OnFailed.AddListener(error =>
{
    // The offer wall could not be shown. error.Type is one of NotInitialized, NotReady,
    // OfferwallUnavailable or Internal.
    Debug.LogError($"{error.Type}: {error.Message}");
});
events.OnRewardReceived.AddListener(reward =>
{
    // The player completed an offer. Grant reward.Amount of your virtual currency.
});
events.OnSessionFailed.AddListener(error =>
{
    // The SDK could not reach AdGem and stopped retrying.
});
```

`OnRewardReceived` carries an `AdGemReward`:

| Property | |
|---|---|
| `Amount` | How much virtual currency to grant. |
| `CampaignId` | The offer the reward is for. |
| `PlayerId` | The player it was issued to. |
| `Signature` | What to match a server postback against. Compare the Base64-decoded bytes, not the string. |
| `RewardRef` | A short handle from the SDK's diagnostics. Quote it in a support ticket. |
| `Source` | `Bridge` if the offer wall reported it, `Poll` if the SDK found it by checking with AdGem. |

Rewards can arrive after `OnClosed`: the SDK keeps checking for completed offers for a while after the wall closes, so keep your reward handling in place.

Events are raised on Unity's main thread, so listeners can touch the scene and call back into `AdGem` — `AdGem.Close()` from `OnRewardReceived`, for example — without dispatching of their own.

Listeners stay registered until you remove them, including across `AdGem.Close()`. If you add them in a MonoBehaviour's `Start()`, remove them in its `OnDestroy()`:

```csharp
public class AdGemDemoController : MonoBehaviour
{
    private void Start()
    {
        ...
        AdGem.Events.OnRewardReceived.AddListener(OnRewardReceived);
        AdGem.Events.OnClosed.AddListener(OnOfferwallClosed);
        ...
    }

    private void OnDestroy()
    {
        ...
        AdGem.Events.OnRewardReceived.RemoveListener(OnRewardReceived);
        AdGem.Events.OnClosed.RemoveListener(OnOfferwallClosed);
        ...
    }
}
```

### Show Offer Wall

Use the `AdGem` class to show Offer Wall in your project:

```csharp
AdGem.ShowOfferwall()
```

### Shut the SDK Down

`AdGem.Close()` tears the SDK down and dismisses the offer wall if it is showing. Afterwards both
`Initialize` and `SetPlayerMetaData` have to be called again.

```csharp
AdGem.Close()
```

### Optional Parameters

You can optimize your revenue potential by segmenting your users using the optional parameters available in the Unity SDK. Please visit [Optional Parameters](https://docs.adgem.com/publisher-support/unity-optional-parameters/) to learn more.