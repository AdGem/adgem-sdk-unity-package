using System;
using UnityEngine;
using UnityEngine.UI;
using AdGemUnity.Runtime;
using Random = UnityEngine.Random;

public class AdGemDemoController : MonoBehaviour
{
	[SerializeField] private AdGemDemoLogger logger;
	[SerializeField] private Button showOfferwallButton;
	[SerializeField] private string appId = "1";

	private void Start()
	{
		showOfferwallButton.onClick.AddListener(OnShowOfferwallClicked);

		BindAdGemEvents();

		// You have to initialize the SDK before anything else.
		AdGem.Initialize(new AdGemConfig(appId));

		// You have to set the player metadata before showing offerwall.
		SetPlayerMetadata();
	}

	private void OnDestroy()
	{
		UnbindAdGemEvents();
	}

	private void BindAdGemEvents()
	{
		var events = AdGem.Events;
		events.OnOpened.AddListener(OnOfferwallOpened);
		events.OnClosed.AddListener(OnOfferwallClosed);
		events.OnFailed.AddListener(OnOfferwallFailed);
		events.OnRewardReceived.AddListener(OnRewardReceived);
		events.OnSessionFailed.AddListener(OnSessionFailed);
	}

	private void UnbindAdGemEvents()
	{
		var events = AdGem.Events;
		events.OnOpened.RemoveListener(OnOfferwallOpened);
		events.OnClosed.RemoveListener(OnOfferwallClosed);
		events.OnFailed.RemoveListener(OnOfferwallFailed);
		events.OnRewardReceived.RemoveListener(OnRewardReceived);
		events.OnSessionFailed.RemoveListener(OnSessionFailed);
	}

	private void SetPlayerMetadata()
	{
		var id = Guid.NewGuid().ToString();
		var metadata = new PlayerMetadata(id)
		{
			// All these fields are optional
			gender = PlayerMetadata.Gender.MALE,
			age = Random.Range(12, 87),
			placement = Random.Range(1, 1195),
			createdAt = DateTime.Now,
			isPayer = true,
			iapTotalUsd = Random.Range(1.99f, 1267)
		};

		// Custom fields are also optional. Only 5 values will be set.
		metadata.customFields.AddRange(new[]
		{
			"uno",
			"two",
			"tres",
			"quattro",
			"fifth",
			"won't be added"
		});

		AdGem.SetPlayerMetaData(metadata);
	}

	private void OnShowOfferwallClicked()
	{
		AdGem.ShowOfferwall();
	}

	private void OnOfferwallOpened()
	{
		logger.LogMessage("Offerwall Opened.");
	}

	private void OnOfferwallClosed()
	{
		logger.LogMessage("Offerwall Closed.");
	}

	private void OnOfferwallFailed(AdGemError error)
	{
		logger.LogError($"Offerwall Failed: {error.Type}: {error.Message}");
	}

	private void OnRewardReceived(AdGemReward reward)
	{
		logger.LogMessage($"Reward Received: {reward.Amount} for campaign {reward.CampaignId} " +
		                  $"(via {reward.Source}, ref {reward.RewardRef})");
	}

	private void OnSessionFailed(AdGemError error)
	{
		logger.LogError($"Session Failed: {error.Message}");
	}
}