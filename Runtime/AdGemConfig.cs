using UnityEngine;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// Values that identify the integration and stay constant for the lifetime of the SDK.
	/// Passed to <see cref="AdGem.Initialize"/>.
	/// </summary>
	/// <remarks>
	/// An object rather than a bare app ID, so that further values can be added without changing the
	/// <see cref="AdGem.Initialize"/> signature.
	/// </remarks>
	public class AdGemConfig
	{
		/// <summary>
		/// Required: the AdGem application ID from the publisher dashboard.
		/// </summary>
		public string AppId { get; }

		/// <param name="appId">The AdGem application ID from the publisher dashboard.</param>
		public AdGemConfig(string appId)
		{
			AppId = appId != null ? appId.Trim() : string.Empty;
		}

		/// <summary>
		/// Reports whether the config can be used, logging what is wrong with it.
		/// </summary>
		internal bool IsValid()
		{
			if (string.IsNullOrEmpty(AppId))
			{
				Debug.LogError("[AdGem] App ID can not be empty.");
				return false;
			}

			return true;
		}
	}
}
