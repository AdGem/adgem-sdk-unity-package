namespace AdGemUnity.Runtime
{
	internal interface IAdGem
	{
		public void Initialize(AdGemConfig config);
		public void Close();
		public void ShowOfferwall();
		public void SetPlayerMetaData(PlayerMetadata metadata);
	}
}
