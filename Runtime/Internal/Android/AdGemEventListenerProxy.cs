using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// Receives com.adgem.android.OfferwallEvent: the wall opening and closing, rewards, and a failed
	/// session.
	/// </summary>
	[Preserve]
	internal class AdGemEventListenerProxy : AndroidJavaProxy
	{
		private readonly AdGemEvents _events;

		internal AdGemEventListenerProxy(AdGemEvents events)
			: base("com.adgem.android.OfferwallEventListener")
		{
			_events = events;
		}

		/// <remarks>
		/// Everything is read before deferring, since Unity disposes the argument when this returns.
		/// </remarks>
		[Preserve]
		public void onOfferwallEvent(AndroidJavaObject offerwallEvent)
		{
			Action deliver;

			try
			{
				deliver = Read(offerwallEvent);
			}
			catch (Exception e)
			{
				// Thrown back into Java, this would surface as the SDK's own failure.
				Debug.LogException(e);
				return;
			}

			if (deliver != null)
				AdGemAsyncCallbackHelper.Queue(deliver);
		}

		private Action Read(AndroidJavaObject offerwallEvent)
		{
			var kind = AndroidUtils.EnumName(offerwallEvent, "getKind");

			// Matching on the constant name relies on the -keep rule for OfferwallEvent$Kind.
			switch (kind)
			{
				case "OFFERWALL_OPENED":
					return _events.OnOpened.Invoke;

				case "OFFERWALL_CLOSED":
					return _events.OnClosed.Invoke;

				case "SESSION_FAILED":
				{
					AdGemError error;
					using (var javaError = offerwallEvent.Call<AndroidJavaObject>("getError"))
					{
						error = AndroidUtils.ToAdGemError(javaError);
					}

					return () => _events.OnSessionFailed.Invoke(error);
				}

				case "REWARD_RECEIVED":
				{
					var reward = new AdGemReward(
						AndroidUtils.IntValue(offerwallEvent, "getAmount") ?? 0,
						AndroidUtils.LongValue(offerwallEvent, "getCampaignId") ?? 0,
						offerwallEvent.Call<string>("getUser"),
						offerwallEvent.Call<string>("getSignature"),
						offerwallEvent.Call<string>("getRewardRef"),
						AdGemReward.ToSource(offerwallEvent.Call<string>("getSource")));

					return () => _events.OnRewardReceived.Invoke(reward);
				}

				default:
					// The SDK adds kinds without notice; this version of the package has nothing to raise.
					// Not gated on Debug.isDebugBuild: this runs on the Android UI thread, not Unity's.
					Debug.Log($"[AdGem] Ignoring offer wall event {kind}.");
					return null;
			}
		}
	}
}
