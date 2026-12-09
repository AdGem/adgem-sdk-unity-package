using System;
using System.Collections.Generic;
using UnityEngine;

namespace AdGemUnity.Runtime
{
	internal class AdGemAsyncCallbackHelper : MonoBehaviour
	{
#nullable enable
		private readonly object _queueLock = new object();
		private readonly List<Action> _queuedActions = new List<Action>();
		private readonly List<Action> _executingActions = new List<Action>();
		private static AdGemAsyncCallbackHelper? _instance;

		private const string TAG = nameof(AdGemAsyncCallbackHelper);

		/// <summary>
		/// Creates the pump. Must be called from the Unity thread, since creating a GameObject anywhere
		/// else is illegal and <see cref="Queue"/> runs on a platform thread.
		/// </summary>
		internal static void EnsureCreated()
		{
			if (_instance != null)
				return;

			_instance = new GameObject(nameof(AdGemAsyncCallbackHelper))
				.AddComponent<AdGemAsyncCallbackHelper>();

			DontDestroyOnLoad(_instance.gameObject);
		}

		/// <summary>
		/// Hands work to the Unity thread. Safe to call from any thread, but only once
		/// <see cref="EnsureCreated"/> has run — anything queued before that is dropped.
		/// </summary>
		internal static void Queue(Action? action)
		{
			if (action == null)
			{
				Debug.LogWarning($"{TAG} Trying to queue null action");
				return;
			}

			var instance = _instance;
			if (instance == null)
			{
				Debug.LogWarning($"{TAG} Instance is null. Will not queue action.");
				return;
			}

			lock (instance._queueLock)
			{
				instance._queuedActions.Add(action);
			}
		}

		private void Update()
		{
			MoveQueuedActionsToExecuting();
			while (_executingActions.Count > 0)
			{
				var action = _executingActions[0];
				_executingActions.RemoveAt(0);

				// One listener throwing must not hold up the callbacks queued behind it.
				try
				{
					action();
				}
				catch (Exception e)
				{
					Debug.LogException(e);
				}
			}
		}

		private void MoveQueuedActionsToExecuting()
		{
			lock (_queueLock)
			{
				while (_queuedActions.Count > 0)
				{
					var action = _queuedActions[0];
					_executingActions.Add(action);
					_queuedActions.RemoveAt(0);
				}
			}
		}
#nullable disable
	}
}
