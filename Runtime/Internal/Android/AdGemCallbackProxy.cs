using UnityEngine;
using UnityEngine.Scripting;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// Receives the one thing OfferwallEventListener does not report: why the offer wall could not be
	/// shown. Everything else comes through <see cref="AdGemEventListenerProxy"/>.
	/// </summary>
	[Preserve]
	internal class AdGemCallbackProxy : AndroidJavaProxy
	{
		private readonly AdGemEvents _events;

		internal AdGemCallbackProxy(AdGemEvents events)
			: base("com.adgem.android.OfferwallCallback")
		{
			_events = events;
		}

		[Preserve]
		public void onOfferwallLoadingFailed(AndroidJavaObject error)
		{
			// The wrapper is only valid for the duration of this call, so read it before deferring.
			var adGemError = AndroidUtils.ToAdGemError(error);

			AdGemAsyncCallbackHelper.Queue(() =>
			{
				_events.OnFailed.Invoke(adGemError);
			});
		}

		// The rest of the interface, reported through the event listener instead. They have default
		// implementations in Java, but Unity's proxy answers a method it cannot find by throwing back
		// into the SDK, so each one still needs a body here.

		[Preserve]
		public void onOfferwallLoadingStarted()
		{
		}

		[Preserve]
		public void onOfferwallLoadingFinished()
		{
		}

		[Preserve]
		public void onOfferwallRewardReceived(int amount)
		{
		}

		[Preserve]
		public void onOfferwallClosed()
		{
		}
	}
}
