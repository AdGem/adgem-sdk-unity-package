using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Keeps the demo UI clickable regardless of the project's Active Input
/// Handling setting. The scene ships with the legacy StandaloneInputModule;
/// when only the new Input System is enabled it is swapped for
/// InputSystemUIInputModule at startup.
/// </summary>
[RequireComponent(typeof(EventSystem))]
public class AdGemDemoInputBootstrap : MonoBehaviour
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
	private void Awake()
	{
		var legacyModule = GetComponent<StandaloneInputModule>();
		if (legacyModule != null)
		{
			DestroyImmediate(legacyModule);
		}

		if (GetComponent<InputSystemUIInputModule>() == null)
		{
			gameObject.AddComponent<InputSystemUIInputModule>();
		}
	}
#endif
}
