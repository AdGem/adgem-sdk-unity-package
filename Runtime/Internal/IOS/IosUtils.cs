using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

namespace AdGemUnity.Runtime
{
	internal static class IosUtils
	{
		internal delegate void ActionVoidCallbackDelegate(IntPtr actionPtr);

		internal delegate void ActionErrorCallbackDelegate(IntPtr actionPtr, int code, string message);

		internal delegate void ActionRewardCallbackDelegate(IntPtr actionPtr, int amount, long campaignId,
			string user, string signature, string rewardRef, string source);

		[MonoPInvokeCallback(typeof(ActionVoidCallbackDelegate))]
		internal static void ActionVoidCallback(IntPtr actionPtr)
		{
			if (Debug.isDebugBuild)
				Debug.Log("[AdGem] ActionVoidCallback");

			var action = Resolve<Action>(actionPtr);
			if (action == null)
				return;

			Guard(() => action());
		}

		[MonoPInvokeCallback(typeof(ActionErrorCallbackDelegate))]
		internal static void ActionErrorCallback(IntPtr actionPtr, int code, string message)
		{
			if (Debug.isDebugBuild)
				Debug.Log($"[AdGem] ActionErrorCallback: {code} {message}");

			var action = Resolve<Action<int, string>>(actionPtr);
			if (action == null)
				return;

			Guard(() => action(code, message));
		}

		[MonoPInvokeCallback(typeof(ActionRewardCallbackDelegate))]
		internal static void ActionRewardCallback(IntPtr actionPtr, int amount, long campaignId, string user,
			string signature, string rewardRef, string source)
		{
			var reward = new AdGemReward(amount, campaignId, user, signature, rewardRef,
				AdGemReward.ToSource(source));

			if (Debug.isDebugBuild)
				Debug.Log($"[AdGem] ActionRewardCallback: {reward}");

			var action = Resolve<Action<AdGemReward>>(actionPtr);
			if (action == null)
				return;

			Guard(() => action(reward));
		}

		/// <summary>
		/// Runs work a native caller is waiting on. The work only queues the callback, but an exception
		/// unwinding into Objective-C is undefined behaviour, so nothing leaves this frame.
		/// </summary>
		private static void Guard(Action work)
		{
			try
			{
				work();
			}
			catch (Exception e)
			{
				Debug.LogException(e);
			}
		}

		private static T Resolve<T>(IntPtr actionPtr) where T : class
		{
			if (actionPtr == IntPtr.Zero)
				return null;

			var target = GCHandle.FromIntPtr(actionPtr).Target;
			if (target is T action)
				return action;

			Debug.LogError($"[AdGem] Native callback pointer did not resolve to {typeof(T)}.");
			return null;
		}
	}
}
