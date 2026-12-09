using System;
using UnityEngine;

namespace AdGemUnity.Runtime
{
	internal static class AndroidUtils
	{
		private static AndroidJavaObject _activity;

		internal static AndroidJavaObject Activity
		{
			get
			{
				if (_activity != null)
					return _activity;

				var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
				_activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

				return _activity;
			}
		}

		/// <summary>
		/// Runs the given work on the Android UI thread, which is a different thread from the one Unity runs
		/// scripts on. Parts of the AdGem SDK are documented as main thread only.
		/// </summary>
		internal static void RunOnUiThread(AndroidJavaRunnable runnable)
		{
			Activity.Call("runOnUiThread", runnable);
		}

		/// <summary>
		/// Reads a com.adgem.android.AdGemError.
		/// </summary>
		/// <remarks>
		/// Does not dispose <paramref name="error"/>: a proxy argument belongs to Unity, which disposes it
		/// when the call returns, and any other wrapper belongs to the caller.
		/// </remarks>
		internal static AdGemError ToAdGemError(AndroidJavaObject error)
		{
			if (error == null)
				return new AdGemError(AdGemErrorType.Internal, "Unknown error");

			string typeName = null;
			string message = null;

			try
			{
				typeName = EnumName(error, "getKind");
				message = error.Call<string>("getMessage");
			}
			catch (Exception e)
			{
				Debug.LogException(e);
			}

			return new AdGemError(ToErrorType(typeName), message);
		}

		/// <summary>
		/// The name of the enum constant a getter returns, or null when it returns null.
		/// </summary>
		internal static string EnumName(AndroidJavaObject target, string getter)
		{
			using (var value = target.Call<AndroidJavaObject>(getter))
			{
				return value?.Call<string>("name");
			}
		}

		/// <summary>
		/// The value of a getter returning a boxed java.lang.Integer, which arrives as an object rather
		/// than an int.
		/// </summary>
		internal static int? IntValue(AndroidJavaObject target, string getter)
		{
			using (var value = target.Call<AndroidJavaObject>(getter))
			{
				return value?.Call<int>("intValue");
			}
		}

		/// <summary>
		/// The value of a getter returning a boxed java.lang.Long.
		/// </summary>
		internal static long? LongValue(AndroidJavaObject target, string getter)
		{
			using (var value = target.Call<AndroidJavaObject>(getter))
			{
				return value?.Call<long>("longValue");
			}
		}

		/// <remarks>
		/// Matching on the constant name relies on the -keep rule for AdGemError$Kind surviving R8.
		/// Without it every error arrives as Internal.
		/// </remarks>
		private static AdGemErrorType ToErrorType(string name)
		{
			switch (name)
			{
				case "NOT_INITIALIZED":
					return AdGemErrorType.NotInitialized;
				case "NOT_READY":
					return AdGemErrorType.NotReady;
				case "OFFERWALL_UNAVAILABLE":
					return AdGemErrorType.OfferwallUnavailable;
				case "SESSION_FAILED":
					return AdGemErrorType.SessionFailed;
				default:
					return AdGemErrorType.Internal;
			}
		}
	}
}
