using System;
using System.IO;
using System.Text.RegularExpressions;
using JetBrains.Annotations;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Callbacks;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif
using UnityEngine;

namespace AdGemUnity.Editor
{
	public class AdGemBuildPostprocess : IPostGenerateGradleAndroidProject
	{
		private const int CALLBACK_ORDER = 117;

		public int callbackOrder { get; } = CALLBACK_ORDER;

		private const string ADGEM_ANDROID_SDK_COORDINATE = "com.adgem:adgem-android";
		private const string ADGEM_ANDROID_SDK_VERSION = "6.1.0";

		private const string PROGUARD_FILE_NAME = "proguard-unity.txt";

		/// <summary>
		/// Identifies rules this callback wrote. Bump it whenever PROGUARD_RULES changes, so that a
		/// re-export over a directory holding an older set replaces them.
		/// </summary>
		private const string PROGUARD_RULES_MARKER = "# AdGem Unity package keep rules (v3)";

		private static readonly string[] PROGUARD_RULES =
		{
			PROGUARD_RULES_MARKER,
			"# The AdGem Unity package reaches the SDK's public API by name, over JNI, so R8 cannot see",
			"# those references. The SDK's own consumer rules only keep its internal package.",
			"-keep class com.adgem.android.AdGem { *; }",
			"-keep class com.adgem.android.AdGemConfig { *; }",
			"-keep class com.adgem.android.AdGemConfig$Builder { *; }",
			"-keep class com.adgem.android.AdGemError { *; }",
			"-keep class com.adgem.android.AdGemError$Kind { *; }",
			"-keep interface com.adgem.android.OfferwallCallback { *; }",
			"-keep interface com.adgem.android.OfferwallEventListener { *; }",
			"-keep class com.adgem.android.OfferwallEvent { *; }",
			"-keep class com.adgem.android.OfferwallEvent$Kind { *; }",
			"-keep class com.adgem.android.PlayerMetadata { *; }",
			"-keep class com.adgem.android.PlayerMetadata$* { *; }"
		};

		private const string ADGEM_IOS_SDK_PACKAGE_URL = "https://github.com/AdGem/ios-sdk-package.git";
		private const string ADGEM_IOS_SDK_PACKAGE_PRODUCT = "AdGem";
		private const string ADGEM_IOS_SDK_PACKAGE_VERSION = "3.6.0";

		public void OnPostGenerateGradleAndroidProject(string path)
		{
			try
			{
				if (!AddSdkDependency(path))
					Debug.LogError("AdGem SDK will not work correctly.");

				if (!AddProguardRules(path))
					Debug.LogError("AdGem SDK will not work correctly in minified builds.");
			}
			catch (Exception e)
			{
				Debug.LogException(e);
				Debug.LogError("AdGem SDK will not work correctly");
			}
		}

		/// <summary>
		/// Declares the AdGem Android SDK in the generated Gradle project so that Gradle resolves it, and its
		/// transitive dependencies, from Maven Central. Unity's own settings/base templates already register
		/// mavenCentral(), so this needs no configuration on the consumer's side.
		/// </summary>
		private bool AddSdkDependency(string path)
		{
			var buildGradlePath = Path.Combine(path, "build.gradle");
			if (!File.Exists(buildGradlePath))
			{
				Debug.LogError($"Could not find the generated Gradle build file at {buildGradlePath}.");
				return false;
			}

			var buildGradle = File.ReadAllText(buildGradlePath);

			var declaration = $"{ADGEM_ANDROID_SDK_COORDINATE}:{ADGEM_ANDROID_SDK_VERSION}";

			// Already declared, either by a previous run of this callback or by the consumer's own template.
			if (buildGradle.Contains(declaration))
				return true;

			// Unity re-exports over the previous Gradle project, so a declaration written by an older
			// version of this callback may still be present. Rewrite it in place rather than skipping,
			// which would silently keep building against the outdated SDK.
			var stale = new Regex($"{Regex.Escape(ADGEM_ANDROID_SDK_COORDINATE)}:[^'\"]+");
			if (stale.IsMatch(buildGradle))
			{
				File.WriteAllText(buildGradlePath, stale.Replace(buildGradle, declaration));
				return true;
			}

			// Anchored to column zero so that only the module's own block matches. A consumer's custom
			// mainTemplate.gradle may open with a buildscript block, whose nested dependencies would
			// otherwise match first and take an implementation declaration that is invalid there.
			var dependenciesBlock = Regex.Match(buildGradle, @"^dependencies\s*\{[^\n]*\n", RegexOptions.Multiline);
			if (!dependenciesBlock.Success)
			{
				Debug.LogError($"Could not find a top-level dependencies block in {buildGradlePath}.");
				return false;
			}

			var dependency = $"    implementation '{declaration}'\n";
			var insertAt = dependenciesBlock.Index + dependenciesBlock.Length;

			File.WriteAllText(buildGradlePath, buildGradle.Insert(insertAt, dependency));

			return true;
		}

		/// <summary>
		/// Keeps the AdGem SDK's public API from being renamed when the consumer enables minification. The
		/// generated module already declares proguard-unity.txt in consumerProguardFiles, so rules appended
		/// here reach the application module without touching the Gradle files.
		/// </summary>
		private bool AddProguardRules(string path)
		{
			var proguardPath = Path.Combine(path, PROGUARD_FILE_NAME);
			if (!File.Exists(proguardPath))
			{
				Debug.LogError($"Could not find the generated ProGuard configuration at {proguardPath}.");
				return false;
			}

			// Already appended by a previous run of this callback.
			if (File.ReadAllText(proguardPath).Contains(PROGUARD_RULES_MARKER))
				return true;

			// Unity writes the file without a trailing newline, so the rules open one of their own. The
			// explicit LF keeps the appended lines consistent with the rest of the generated file.
			File.AppendAllText(proguardPath, "\n" + string.Join("\n", PROGUARD_RULES) + "\n");

			return true;
		}

		[PostProcessBuild(CALLBACK_ORDER)]
		[UsedImplicitly]
		public static void OnPostProcessBuild(BuildTarget target, string path)
		{
#if UNITY_IOS
			if (target != BuildTarget.iOS)
				return;

			ModifyProject(path);
#endif
		}

#if UNITY_IOS
		private static void ModifyProject(string projectPath)
		{
			try
			{
				var path = PBXProject.GetPBXProjectPath(projectPath);
				var contents = File.ReadAllText(path);
				var project = new PBXProject();
				project.ReadFromString(contents);
				var target = project.GetUnityMainTargetGuid();

				project.SetBuildProperty(project.GetUnityFrameworkTargetGuid(), "ENABLE_BITCODE", "NO");

				project.SetBuildProperty(target, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
				project.SetBuildProperty(project.GetUnityFrameworkTargetGuid(), "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES",
					"NO");

				if (!contents.Contains(ADGEM_IOS_SDK_PACKAGE_URL))
					AddSdkPackage(project, target);

				project.WriteToFile(path);
			}
			catch (Exception e)
			{
				Debug.LogException(e);
			}
		}

		/// <summary>
		/// Declares the AdGem iOS SDK as a Swift Package so that Xcode resolves it on build. The product is
		/// linked against UnityFramework, which compiles AdGemBridge.mm, and attached to the main target so
		/// that Xcode embeds the dynamic framework into the application bundle.
		/// </summary>
		private static void AddSdkPackage(PBXProject project, string mainTargetGuid)
		{
			var package = project.AddRemotePackageReferenceAtVersionUpToNextMajor(ADGEM_IOS_SDK_PACKAGE_URL,
				ADGEM_IOS_SDK_PACKAGE_VERSION);

			project.AddRemotePackageFrameworkToProject(project.GetUnityFrameworkTargetGuid(),
				ADGEM_IOS_SDK_PACKAGE_PRODUCT, package, false);
			project.AddRemotePackageFrameworkToProject(mainTargetGuid, ADGEM_IOS_SDK_PACKAGE_PRODUCT, package, false);
		}
#endif
	}
}
