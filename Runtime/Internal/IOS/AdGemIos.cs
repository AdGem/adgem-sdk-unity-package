#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace AdGemUnity.Runtime
{
	internal class AdGemIos : IAdGem
	{
		private readonly AdGemEvents _events;

		/// <summary>
		/// Whether an offer wall is on screen. The SDK does not guard against presenting twice.
		/// </summary>
		private bool _offerwallShowing;

#if UNITY_IOS && !UNITY_EDITOR
		/// <summary>
		/// Keeps the callback closures alive for as long as the native delegate can call them. One
		/// implementation per process, so these are allocated once and never freed.
		/// </summary>
		private readonly GCHandle[] _callbackHandles;
#endif

		internal AdGemIos(AdGemEvents events)
		{
			_events = events;

#if UNITY_IOS && !UNITY_EDITOR
			Action<int, string> failed = OnFailed;
			Action opened = OnOpened;
			Action closed = OnClosed;
			Action<int, string> sessionFailed = OnSessionFailed;
			Action<AdGemReward> rewardReceived = OnRewardReceived;

			_callbackHandles = new[]
			{
				GCHandle.Alloc(failed),
				GCHandle.Alloc(opened),
				GCHandle.Alloc(closed),
				GCHandle.Alloc(sessionFailed),
				GCHandle.Alloc(rewardReceived)
			};

			_adgemSetDelegate(
				IosUtils.ActionErrorCallback, GCHandle.ToIntPtr(_callbackHandles[0]),
				IosUtils.ActionVoidCallback, GCHandle.ToIntPtr(_callbackHandles[1]),
				IosUtils.ActionVoidCallback, GCHandle.ToIntPtr(_callbackHandles[2]),
				IosUtils.ActionErrorCallback, GCHandle.ToIntPtr(_callbackHandles[3]),
				IosUtils.ActionRewardCallback, GCHandle.ToIntPtr(_callbackHandles[4]));
#endif
		}

		public void Initialize(AdGemConfig config)
		{
#if UNITY_IOS && !UNITY_EDITOR
			_adgemInitialize(config.AppId, AdGemFrameworkInfo.Name, AdGemFrameworkInfo.FrameworkVersion,
				AdGemFrameworkInfo.SdkVersion);
#endif
		}

		public void Close()
		{
			// Cleared here as well as on the closed event: the SDK only reports a close for a wall that
			// was actually showing.
			_offerwallShowing = false;

#if UNITY_IOS && !UNITY_EDITOR
			_adgemClose();
#endif
		}

		public void ShowOfferwall()
		{
			if (_offerwallShowing)
			{
				Debug.LogWarning("[AdGem] The offer wall is already showing; ignoring ShowOfferwall().");
				return;
			}

			_offerwallShowing = true;

#if UNITY_IOS && !UNITY_EDITOR
			_adgemShowOfferwall();
#endif
		}

		public void SetPlayerMetaData(PlayerMetadata metadata)
		{
#if UNITY_IOS && !UNITY_EDITOR
			_adgemSetPlayer(
				metadata.id,
				metadata.HasAge ? metadata.age : NOT_SET,
				(int)metadata.gender,
				metadata.HasLevel ? metadata.level : NOT_SET,
				metadata.HasPlacement ? metadata.placement : NOT_SET,
				metadata.HasCreatedAt, metadata.CreatedAtUnixMilliseconds / 1000d,
				metadata.isPayer,
				metadata.HasIapTotalUsd ? metadata.iapTotalUsd : NOT_SET,
				metadata.GetCustomField(0), metadata.GetCustomField(1), metadata.GetCustomField(2),
				metadata.GetCustomField(3), metadata.GetCustomField(4));
#endif
		}

		// The native callbacks. Each one queues rather than invokes: the SDK fires most of them from
		// inside its WebKit callbacks, so a listener calling back into AdGem would re-enter it mid-call.
		// That also matches where Android delivers. Anything read before the queue drains -- the
		// marshalled message, the _offerwallShowing latch -- is handled here rather than deferred.

		private void OnOpened()
		{
			AdGemAsyncCallbackHelper.Queue(_events.OnOpened.Invoke);
		}

		private void OnClosed()
		{
			_offerwallShowing = false;

			AdGemAsyncCallbackHelper.Queue(_events.OnClosed.Invoke);
		}

		private void OnRewardReceived(AdGemReward reward)
		{
			AdGemAsyncCallbackHelper.Queue(() => _events.OnRewardReceived.Invoke(reward));
		}

		private void OnFailed(int code, string message)
		{
			var errorType = ToErrorType(code);

			// Only OfferwallUnavailable can arrive while a wall is up, and that one still ends with a
			// close; the others are reported before anything is presented.
			if (errorType != AdGemErrorType.OfferwallUnavailable)
				_offerwallShowing = false;

			var error = new AdGemError(errorType, message);

			AdGemAsyncCallbackHelper.Queue(() => _events.OnFailed.Invoke(error));
		}

		private void OnSessionFailed(int code, string message)
		{
			var error = new AdGemError(ToErrorType(code), message);

			AdGemAsyncCallbackHelper.Queue(() => _events.OnSessionFailed.Invoke(error));
		}

		/// <remarks>
		/// Mirrors AdGemErrorCode. 0 is the bridge's marker for an error from another domain.
		/// </remarks>
		private static AdGemErrorType ToErrorType(int code)
		{
			switch (code)
			{
				case 1:
					return AdGemErrorType.NotInitialized;
				case 2:
					return AdGemErrorType.NotReady;
				case 3:
					return AdGemErrorType.OfferwallUnavailable;
				case 5:
					return AdGemErrorType.SessionFailed;
				default:
					return AdGemErrorType.Internal;
			}
		}

#if UNITY_IOS && !UNITY_EDITOR
		private const int NOT_SET = -1;

		[DllImport("__Internal")]
		private static extern void _adgemSetDelegate(
			IosUtils.ActionErrorCallbackDelegate onFailed, IntPtr onFailedPtr,
			IosUtils.ActionVoidCallbackDelegate onOpened, IntPtr onOpenedPtr,
			IosUtils.ActionVoidCallbackDelegate onClosed, IntPtr onClosedPtr,
			IosUtils.ActionErrorCallbackDelegate onSessionFailed, IntPtr onSessionFailedPtr,
			IosUtils.ActionRewardCallbackDelegate onReward, IntPtr onRewardPtr);

		[DllImport("__Internal")]
		private static extern void _adgemInitialize(string appId, string frameworkName, string frameworkVersion,
			string frameworkSdkVersion);

		[DllImport("__Internal")]
		private static extern void _adgemClose();

		[DllImport("__Internal")]
		private static extern void _adgemShowOfferwall();

		// The bools are marshalled as one byte to match C's bool; the P/Invoke default is a four-byte
		// Win32 BOOL.
		[DllImport("__Internal")]
		private static extern void _adgemSetPlayer(string playerId, int age, int gender, int level,
			long placement,
			[MarshalAs(UnmanagedType.I1)] bool hasCreatedAt, double createdAtEpochSeconds,
			[MarshalAs(UnmanagedType.I1)] bool isPayer, double iapTotalUsd,
			string custom1, string custom2, string custom3, string custom4, string custom5);
#endif
	}
}
