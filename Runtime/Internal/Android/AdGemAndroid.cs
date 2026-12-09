using UnityEngine;

namespace AdGemUnity.Runtime
{
	internal class AdGemAndroid : IAdGem
	{
		private const string ADGEM_CLASS = "com.adgem.android.AdGem";
		private const string CONFIG_BUILDER_CLASS = "com.adgem.android.AdGemConfig$Builder";
		private const string METADATA_BUILDER_CLASS = "com.adgem.android.PlayerMetadata$Builder";
		private const string GENDER_CLASS = "com.adgem.android.PlayerMetadata$Gender";
		private const string DATE_CLASS = "java.util.Date";

		private readonly AdGemEvents _events;
		private readonly AdGemCallbackProxy _callbackProxy;
		private readonly AdGemEventListenerProxy _eventListenerProxy;
		private readonly AndroidJavaObject _adGem;

		private string _registeredAppId;

		internal AdGemAndroid(AdGemEvents events)
		{
			_events = events;
			_callbackProxy = new AdGemCallbackProxy(events);
			_eventListenerProxy = new AdGemEventListenerProxy(events);

			using (var adGemClass = new AndroidJavaClass(ADGEM_CLASS))
			{
				_adGem = adGemClass.CallStatic<AndroidJavaObject>("get");
			}
		}

		public void Initialize(AdGemConfig config)
		{
			using (var builder = new AndroidJavaObject(CONFIG_BUILDER_CLASS, config.AppId))
			{
				Set(builder, "framework", AdGemFrameworkInfo.Name, AdGemFrameworkInfo.FrameworkVersion,
					AdGemFrameworkInfo.SdkVersion);

				using (var javaConfig = builder.Call<AndroidJavaObject>("build"))
				{
					_adGem.Call("initialize", AndroidUtils.Activity, javaConfig);
				}
			}

			// The SDK drops registered callbacks and listeners when it is closed or initialized with a
			// different App ID, and ignores any registered before initialize(), so both proxies go back
			// on here. Initializing with the same App ID leaves them in place.
			if (_registeredAppId == config.AppId)
				return;

			// Registration is main-thread only, and that is not the thread Unity runs scripts on.
			AndroidUtils.RunOnUiThread(() =>
			{
				_adGem.Call("registerOfferwallCallback", _callbackProxy);
				_adGem.Call("registerOfferwallEventListener", _eventListenerProxy);
			});
			_registeredAppId = config.AppId;
		}

		public void Close()
		{
			_registeredAppId = null;

			// Not deferred: initialize() runs inline, so a queued teardown would land after the core a
			// following Initialize() built. Safe from any thread. It clears the callbacks and listeners
			// itself, after reporting OFFERWALL_CLOSED for a wall that was showing.
			_adGem.Call("close");
		}

		public void ShowOfferwall()
		{
			// Before initialize(), or after close(), the SDK only logs and ignores the call, and no
			// callback is registered to report it. iOS reports NotInitialized here, so do the same.
			if (_registeredAppId == null)
			{
				var error = new AdGemError(AdGemErrorType.NotInitialized,
					"ShowOfferwall() was called before Initialize() or after Close().");
				AdGemAsyncCallbackHelper.Queue(() => _events.OnFailed.Invoke(error));
				return;
			}

			// Safe from any thread, unlike registration.
			_adGem.Call("showOfferwall", AndroidUtils.Activity);
		}

		public void SetPlayerMetaData(PlayerMetadata metadata)
		{
			using (var builder = new AndroidJavaObject(METADATA_BUILDER_CLASS, metadata.id))
			{
				SetGender(builder, metadata.gender);

				if (metadata.HasAge)
					Set(builder, "age", metadata.age);
				if (metadata.HasLevel)
					Set(builder, "level", metadata.level);
				if (metadata.HasPlacement)
					Set(builder, "placement", metadata.placement);
				if (metadata.HasIapTotalUsd)
					Set(builder, "iapTotalUsd", (float)metadata.iapTotalUsd);
				if (metadata.HasCreatedAt)
					SetCreatedAt(builder, metadata.CreatedAtUnixMilliseconds);

				Set(builder, "isPayer", metadata.isPayer);

				for (var i = 0; i < PlayerMetadata.MAX_CUSTOM_FIELDS; i++)
				{
					var field = metadata.GetCustomField(i);
					if (!string.IsNullOrEmpty(field))
						Set(builder, $"customField{i + 1}", field);
				}

				using (var playerMetadata = builder.Call<AndroidJavaObject>("build"))
				{
					_adGem.Call("setPlayer", playerMetadata);
				}
			}
		}

		/// <summary>
		/// The SDK serializes the date as UTC itself, so the instant is what crosses.
		/// </summary>
		private static void SetCreatedAt(AndroidJavaObject builder, long unixMilliseconds)
		{
			// The argument has to stay a C# long, or Unity resolves Date(int) and the call fails.
			using (var date = new AndroidJavaObject(DATE_CLASS, unixMilliseconds))
			{
				Set(builder, "createdAt", date);
			}
		}

		private static void SetGender(AndroidJavaObject builder, PlayerMetadata.Gender gender)
		{
			// The SDK omits the field for UNKNOWN, so it needs no special case here.
			string constant;
			switch (gender)
			{
				case PlayerMetadata.Gender.MALE:
					constant = "MALE";
					break;
				case PlayerMetadata.Gender.FEMALE:
					constant = "FEMALE";
					break;
				default:
					constant = "UNKNOWN";
					break;
			}

			using (var genderClass = new AndroidJavaClass(GENDER_CLASS))
			using (var value = genderClass.GetStatic<AndroidJavaObject>(constant))
			{
				Set(builder, "gender", value);
			}
		}

		private static void Set(AndroidJavaObject builder, string method, params object[] args)
		{
			builder.Call<AndroidJavaObject>(method, args).Dispose();
		}
	}
}
