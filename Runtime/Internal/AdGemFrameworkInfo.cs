using UnityEngine;

namespace AdGemUnity.Runtime
{
	/// <summary>
	/// What this package reports about itself in the native SDKs' telemetry, as the framework,
	/// framework version and framework SDK version they attach to every event.
	/// </summary>
	internal static class AdGemFrameworkInfo
	{
		internal const string Name = "unity";

		/// <summary>
		/// This package's version. The publish workflow writes the released version here, so a source
		/// checkout reports the placeholder.
		/// </summary>
		internal const string SdkVersion = "2.0.0";

		internal static string FrameworkVersion => Application.unityVersion;
	}
}
