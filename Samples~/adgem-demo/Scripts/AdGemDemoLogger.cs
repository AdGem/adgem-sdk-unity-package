using UnityEngine;
using UnityEngine.UI;

public class AdGemDemoLogger : MonoBehaviour
{
	[SerializeField] private Text prefab;
	[SerializeField] private Transform contentHolder;

	public void LogMessage(string message)
	{
		Debug.Log(message);

		var text = Instantiate(prefab, contentHolder);
		text.text = message;
		text.color = Color.white;
	}

	public void LogError(string message)
	{
		Debug.LogError(message);

		var text = Instantiate(prefab, contentHolder);
		text.text = message;
		text.color = Color.red;
	}
}