namespace AdGemUnity.Runtime
{
	/// <summary>
	/// How a reward reached the device.
	/// </summary>
	public enum AdGemRewardSource
	{
		/// <summary>
		/// A source this version of the package does not recognise.
		/// </summary>
		Unknown,

		/// <summary>
		/// Reported by the offer wall while it was open.
		/// </summary>
		Bridge,

		/// <summary>
		/// Found by the SDK checking with AdGem for completed offers.
		/// </summary>
		Poll
	}

	/// <summary>
	/// A verified reward, delivered through <see cref="AdGemEvents.OnRewardReceived"/>.
	/// </summary>
	public readonly struct AdGemReward
	{
		/// <summary>
		/// How much virtual currency to grant.
		/// </summary>
		public int Amount { get; }

		/// <summary>
		/// The campaign (offer) the reward is for.
		/// </summary>
		public long CampaignId { get; }

		/// <summary>
		/// The player the reward was issued to, as set through <see cref="AdGem.SetPlayerMetaData"/>.
		/// </summary>
		public string PlayerId { get; }

		/// <summary>
		/// The reward's signature, as the offer wall sent it. The reward carries no conversion ID, so
		/// this is what to match a server postback against.
		/// </summary>
		/// <remarks>
		/// Compare the Base64-decoded bytes rather than this string: one signature can be spelled
		/// several ways that decode to the same value.
		/// </remarks>
		public string Signature { get; }

		/// <summary>
		/// A short handle that appears in the SDK's own diagnostics for this reward. Quote it in a support
		/// ticket; it is too short to use as a key.
		/// </summary>
		public string RewardRef { get; }

		/// <summary>
		/// How the reward reached the device.
		/// </summary>
		public AdGemRewardSource Source { get; }

		internal AdGemReward(int amount, long campaignId, string playerId, string signature, string rewardRef,
			AdGemRewardSource source)
		{
			Amount = amount;
			CampaignId = campaignId;
			PlayerId = playerId ?? string.Empty;
			Signature = signature ?? string.Empty;
			RewardRef = rewardRef ?? string.Empty;
			Source = source;
		}

		/// <summary>
		/// The native SDKs report the source as a string.
		/// </summary>
		internal static AdGemRewardSource ToSource(string source)
		{
			switch (source)
			{
				case "bridge":
					return AdGemRewardSource.Bridge;
				case "poll":
					return AdGemRewardSource.Poll;
				default:
					return AdGemRewardSource.Unknown;
			}
		}

		/// <remarks>
		/// Leaves the signature out: this is what ends up in logs.
		/// </remarks>
		public override string ToString()
		{
			return $"AdGemReward({Amount}, campaign {CampaignId}, via {Source}, ref {RewardRef})";
		}
	}
}
