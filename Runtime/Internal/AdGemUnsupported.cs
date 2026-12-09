using UnityEngine;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// Stand-in for platforms with no native AdGem SDK behind them: the Editor, and any build target
	/// other than Android or iOS.
	/// </summary>
	internal class AdGemUnsupported : IAdGem
	{
		private const string REASON = "The AdGem SDK only runs on Android and iOS devices.";

		public void Initialize(AdGemConfig config)
		{
			Log($"Initialize(appId: {config.AppId})");
		}

		public void Close()
		{
			Log("Close()");
		}

		public void SetPlayerMetaData(PlayerMetadata metadata)
		{
			Log($"SetPlayerMetaData(id: {metadata.id})");
		}

		public void ShowOfferwall()
		{
			Log("ShowOfferwall()");
		}

		private static void Log(string call)
		{
			Debug.Log($"[AdGem] {call} ignored. {REASON}");
		}
	}
}
