using UnityEngine.Events;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// Everything the SDK reports, reached through <see cref="AdGem.Events"/>. Every event is raised on
	/// Unity's main thread.
	/// </summary>
	/// <remarks>
	/// Listeners stay registered across <see cref="AdGem.Close"/> and <see cref="AdGem.Initialize"/>;
	/// removing them is up to the caller.
	/// </remarks>
	public sealed class AdGemEvents
	{
		internal AdGemEvents()
		{
		}

		/// <summary>
		/// The offer wall is in front of the player. Pause audio, timers and gameplay here.
		/// </summary>
		public UnityEvent OnOpened { get; } = new UnityEvent();

		/// <summary>
		/// The offer wall is gone, whatever closed it: the player, a failed load, or
		/// <see cref="AdGem.Close"/>. Raised once for every <see cref="OnOpened"/>.
		/// </summary>
		/// <remarks>
		/// Rewards can still arrive after this, since the SDK keeps checking for completed offers for a
		/// while after the wall closes.
		/// </remarks>
		public UnityEvent OnClosed { get; } = new UnityEvent();

		/// <summary>
		/// The offer wall could not be shown. Inspect <see cref="AdGemError.Type"/> to tell a missing
		/// <see cref="AdGem.Initialize"/> or <see cref="AdGem.SetPlayerMetaData"/> apart from a wall that
		/// failed to load.
		/// </summary>
		/// <remarks>
		/// A wall that fails after it opened is followed by <see cref="OnClosed"/>; a refused
		/// <see cref="AdGem.ShowOfferwall"/> is not, since nothing was opened.
		/// </remarks>
		public UnityEvent<AdGemError> OnFailed { get; } = new UnityEvent<AdGemError>();

		/// <summary>
		/// The player earned a reward, and it passed the SDK's signature check. Raised once per reward.
		/// </summary>
		public UnityEvent<AdGemReward> OnRewardReceived { get; } = new UnityEvent<AdGemReward>();

		/// <summary>
		/// The SDK could not start a session with AdGem and stopped retrying. The error's type is
		/// <see cref="AdGemErrorType.SessionFailed"/>.
		/// </summary>
		public UnityEvent<AdGemError> OnSessionFailed { get; } = new UnityEvent<AdGemError>();
	}
}
