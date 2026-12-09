namespace AdGemUnity.Runtime
{
	/// <summary>
	/// What went wrong.
	/// </summary>
	public enum AdGemErrorType
	{
		/// <summary>
		/// <see cref="AdGem.Initialize"/> has not been called, or <see cref="AdGem.Close"/> has been.
		/// </summary>
		NotInitialized,

		/// <summary>
		/// The SDK is still starting up, or no player has been set via
		/// <see cref="AdGem.SetPlayerMetaData"/>.
		/// </summary>
		NotReady,

		/// <summary>
		/// The offer wall itself could not be loaded or presented.
		/// </summary>
		OfferwallUnavailable,

		/// <summary>
		/// An unexpected failure inside the SDK. Also the fallback for an error type this version of the
		/// package does not recognise.
		/// </summary>
		Internal,

		/// <summary>
		/// The SDK could not start a session with AdGem and stopped retrying. Only raised through
		/// <see cref="AdGemEvents.OnSessionFailed"/>.
		/// </summary>
		SessionFailed
	}

	/// <summary>
	/// A failure, delivered through <see cref="AdGemEvents.OnFailed"/> or
	/// <see cref="AdGemEvents.OnSessionFailed"/>.
	/// </summary>
	public readonly struct AdGemError
	{
		/// <summary>
		/// What went wrong. Prefer this over <see cref="Message"/> when deciding how to react.
		/// </summary>
		public AdGemErrorType Type { get; }

		/// <summary>
		/// Human-readable detail from the native SDK. Intended for logs, not for branching on.
		/// </summary>
		public string Message { get; }

		public AdGemError(AdGemErrorType type, string message)
		{
			Type = type;
			Message = message ?? string.Empty;
		}

		public override string ToString()
		{
			return $"AdGemError({Type}): {Message}";
		}
	}
}
