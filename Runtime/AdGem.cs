using UnityEngine;

namespace AdGemUnity.Runtime
{
#nullable enable
	/// <summary>
	/// Main entry point for communications with AdGem SDK.
	/// </summary>
	/// <remarks>
	/// Call <see cref="Initialize"/> once before anything else, then <see cref="SetPlayerMetaData"/> as
	/// soon as the player's identity is known. The offer wall is only available once both have run.
	/// </remarks>
	public static class AdGem
	{
		/// <summary>
		/// Events about the offer wall and rewards. Add listeners before <see cref="ShowOfferwall"/> to
		/// hear about that call.
		/// </summary>
		public static AdGemEvents Events { get; } = new AdGemEvents();

		/// <summary>
		/// Starts the SDK. Required before any other call.
		/// </summary>
		/// <remarks>
		/// Initializing again with the same App ID is ignored. Initializing with a different App ID
		/// rebuilds the SDK and clears the player, which must then be supplied again via
		/// <see cref="SetPlayerMetaData"/>.
		/// </remarks>
		/// <param name="config">Values identifying the integration. See <see cref="AdGemConfig"/>.</param>
		public static void Initialize(AdGemConfig config)
		{
			if (config == null)
			{
				Debug.LogError("[AdGem] Initialize called with a null config; ignoring.");
				return;
			}

			if (!config.IsValid())
				return;

			Implementation.Initialize(config);
		}

		/// <summary>
		/// Tears the SDK down and dismisses the offer wall if it is showing. Afterwards the player has to
		/// be set again after the next <see cref="Initialize"/>.
		/// </summary>
		public static void Close()
		{
			_implementation?.Close();
		}

		/// <summary>
		/// Sets metadata specific to the user of this application.
		/// Important: has to be called before showing Offerwall.
		/// </summary>
		/// <param name="metadata">Extra information about the player.</param>
		public static void SetPlayerMetaData(PlayerMetadata metadata)
		{
			if (metadata == null)
			{
				Debug.LogError("[AdGem] SetPlayerMetaData called with null metadata; ignoring.");
				return;
			}

			if (!metadata.IsValid())
				return;

			Implementation.SetPlayerMetaData(metadata);
		}

		/// <summary>
		/// Shows offer wall. What happens to it is reported through <see cref="Events"/>, including a
		/// refusal through <see cref="AdGemEvents.OnFailed"/>.
		/// </summary>
		public static void ShowOfferwall()
		{
			Implementation.ShowOfferwall();
		}

		/// <summary>
		/// The platform implementation, built on first use.
		/// </summary>
		private static IAdGem Implementation
		{
			get
			{
				if (_implementation != null)
					return _implementation;

				// Before the implementation, so the pump is in place before anything can call back.
				AdGemAsyncCallbackHelper.EnsureCreated();
				_implementation = CreateImplementation();

				return _implementation;
			}
		}

		private static IAdGem CreateImplementation()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			return new AdGemAndroid(Events);
#elif UNITY_IOS && !UNITY_EDITOR
			return new AdGemIos(Events);
#else
			return new AdGemUnsupported();
#endif
		}

		private static IAdGem? _implementation;
#nullable disable
	}
}
