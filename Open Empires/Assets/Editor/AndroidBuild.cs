using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenEmpires.EditorTools
{
    /// <summary>
    /// Mission 01 Android build entry point. Runs both from the Unity menu and from the command
    /// line:
    ///
    ///   Unity.exe -batchmode -nographics -quit -projectPath "&lt;repo&gt;/Open Empires" ^
    ///       -buildTarget Android ^
    ///       -executeMethod OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine ^
    ///       -logFile "&lt;repo&gt;/logs/unity-android-build.log"
    ///
    /// Environment variables (all optional, see tools/build-android.ps1):
    ///   OPENEMPIRES_APK               output APK path (absolute, default &lt;repo&gt;/builds/OpenEmpires-M01.apk)
    ///   OPENEMPIRES_DEV_BUILD         1 = development player (default 1)
    ///   OPENEMPIRES_ALLOW_DEBUGGING   1 = add BuildOptions.AllowDebugging (default 0)
    ///   OPENEMPIRES_M04               1 = M04 art pass on ValleyM03 (same com.mojantino.valle package)
    ///   OPENEMPIRES_KEYSTORE          dev keystore path (default &lt;repo&gt;/tools/keystore/openempires-dev.keystore)
    ///   OPENEMPIRES_KEYSTORE_PASS     keystore password (default "openempires", dev only)
    ///   OPENEMPIRES_KEYALIAS          key alias (default "openempires")
    ///   OPENEMPIRES_KEYALIAS_PASS     key password (default = keystore password)
    ///
    /// Build output is ARM64 + IL2CPP + landscape, signed with the development keystore when it
    /// exists (Unity's debug keystore otherwise). No secrets are written to the log.
    /// </summary>
    public static class AndroidBuild
    {
        public const string ProjectName = "Open Empires";
        private static bool ArtM04 => GetBool("OPENEMPIRES_M04", false);
        private static bool Refined => ArtM04 || GetBool("OPENEMPIRES_M03", false);
        private static bool Valley => Refined || GetBool("OPENEMPIRES_VALLEY", false);
        public static string BundleIdentifier => Refined ? "com.mojantino.valle" : Valley ? "com.openempires.valley" : "com.openempires.game";
        public const string VersionName = "0.1.0";
        private const int VersionCode = 1;
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string DefaultApkName = "OpenEmpires-M01.apk";

        private static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [MenuItem("OpenEmpires/Android/Build Development APK")]
        public static void BuildFromMenu()
        {
            bool ok = Build(false, out BuildReport report, out string apkPath);
            string message = ok
                ? $"Android APK built:\n{apkPath}\n\n{DescribeReport(report)}"
                : $"Android build FAILED. See Console and logs/unity-android-build.log.\n\n{DescribeReport(report)}";
            EditorUtility.DisplayDialog("OpenEmpires Android Build", message, "OK");
        }

        /// <summary>Entry point used by tools/build-android.ps1 (-executeMethod).</summary>
        public static void BuildFromCommandLine()
        {
            bool ok = Build(false, out BuildReport report, out string apkPath);
            Debug.Log("[AndroidBuild] " + (ok ? "BUILD SUCCEEDED: " + apkPath : "BUILD FAILED"));
            if (!ok)
            {
                // In batch mode a thrown exception or a non-zero Exit is the only reliable way to
                // make Unity return a failing exit code to the wrapper script.
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Applies the Android player settings without building (useful for CI checks).</summary>
        public static void Configure()
        {
            ApplySettings();
            Debug.Log("[AndroidBuild] Android settings configured.");
        }

        public static bool Build(bool interactive, out BuildReport report, out string apkPath)
        {
            report = null;
            apkPath = ResolveApkPath();

            if (!CheckAndroidSupport())
                return false;

            Directory.CreateDirectory(Path.GetDirectoryName(apkPath));
            Directory.CreateDirectory(Path.Combine(RepoRoot, "logs"));

            ApplySettings();

            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            if (Valley) scenes = new[] { Refined ? "Assets/Scenes/ValleyM03.unity" : "Assets/Scenes/Valley.unity" };
            if (scenes.Length == 0)
            {
                if (!File.Exists(ScenePath))
                {
                    Debug.LogError("[AndroidBuild] No enabled scene in EditorBuildSettings and " + ScenePath + " is missing.");
                    return false;
                }
                scenes = new[] { ScenePath };
            }

            bool development = GetBool("OPENEMPIRES_DEV_BUILD", true);
            BuildOptions options = BuildOptions.None;
            if (development) options |= BuildOptions.Development;
            if (GetBool("OPENEMPIRES_ALLOW_DEBUGGING", false)) options |= BuildOptions.AllowDebugging;

            var buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = options,
            };

            Debug.Log("[AndroidBuild] Unity=" + Application.unityVersion);
            Debug.Log("[AndroidBuild] Output=" + apkPath);
            Debug.Log("[AndroidBuild] Scenes=" + string.Join(",", scenes));
            Debug.Log("[AndroidBuild] Development=" + development + " AllowDebugging=" + GetBool("OPENEMPIRES_ALLOW_DEBUGGING", false));
            Debug.Log("[AndroidBuild] Bundle=" + BundleIdentifier + " version=" + VersionName + " code=" + VersionCode);
            Debug.Log("[AndroidBuild] Backend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) +
                      " arch=" + PlayerSettings.Android.targetArchitectures);
            Debug.Log("[AndroidBuild] Signing=" + DescribeSigning());

            bool timing = PlayerSettings.enableFrameTimingStats;
            try
            {
                if (Refined && development) PlayerSettings.enableFrameTimingStats = true;
                report = BuildPipeline.BuildPlayer(buildOptions);
            }
            finally
            {
                if (Refined && development) PlayerSettings.enableFrameTimingStats = timing;
                if (Valley)
                {
                    PlayerSettings.productName = ProjectName;
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.openempires.game");
                    AssetDatabase.SaveAssets();
                }
            }
            bool ok = report != null && report.summary.result == BuildResult.Succeeded;

            WriteBuildResult(report, apkPath, development, ok);

            if (!ok && report != null)
                Debug.LogError("[AndroidBuild] " + DescribeReport(report));

            return ok;
        }

        private static string ResolveApkPath()
        {
            string fromEnv = Environment.GetEnvironmentVariable("OPENEMPIRES_APK");
            if (!string.IsNullOrWhiteSpace(fromEnv))
                return Path.IsPathRooted(fromEnv) ? fromEnv : Path.GetFullPath(Path.Combine(RepoRoot, fromEnv));
            return Path.Combine(RepoRoot, "builds", DefaultApkName);
        }

        private static bool CheckAndroidSupport()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError(
                    "[AndroidBuild] Android Build Support is NOT installed for Unity " + Application.unityVersion +
                    ". Install it with tools/setup-android-tools.ps1 (see docs/BUILD_ANDROID.md).");
                return false;
            }

            string playbackEngines = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines");
            string androidPlayer = Path.Combine(playbackEngines, "AndroidPlayer");
            Debug.Log("[AndroidBuild] AndroidPlayer=" + androidPlayer + " exists=" + Directory.Exists(androidPlayer));

            var tools = ResolveAndroidTools();
            bool embedded = Directory.Exists(Path.Combine(androidPlayer, "SDK"));
            bool sdkOk = Directory.Exists(Path.Combine(tools.sdk, "platforms"));
            bool ndkOk = File.Exists(Path.Combine(tools.ndk, "source.properties"));
            bool jdkOk = File.Exists(Path.Combine(tools.jdk, "bin", "java.exe"));
            Debug.Log("[AndroidBuild] SDK   : " + tools.sdk + " exists=" + sdkOk + " embedded=" + embedded);
            Debug.Log("[AndroidBuild] NDK   : " + tools.ndk + " exists=" + ndkOk);
            Debug.Log("[AndroidBuild] OpenJDK: " + tools.jdk + " exists=" + jdkOk);

            if (!sdkOk && !embedded)
                Debug.LogWarning("[AndroidBuild] Android SDK not found at the configured path or the embedded path. " +
                                 "Set ANDROID_SDK_ROOT / AndroidSdkRoot or install the tools via tools/setup-android-tools.ps1.");
            if (!ndkOk)
                Debug.LogWarning("[AndroidBuild] Android NDK r27c not found at " + tools.ndk +
                                 ". Set ANDROID_NDK_ROOT / AndroidNdkRootR27C or run tools/setup-android-tools.ps1.");
            if (!jdkOk)
                Debug.LogWarning("[AndroidBuild] OpenJDK 17 not found at " + tools.jdk +
                                 ". Set JAVA_HOME / Jdk17.0.18+8Path or run tools/setup-android-tools.ps1.");

            return true;
        }

        private struct AndroidTools
        {
            public string sdk;
            public string ndk;
            public string jdk;
        }

        private static AndroidTools ResolveAndroidTools()
        {
            string root = Environment.GetEnvironmentVariable("OPENEMPIRES_ANDROID_TOOLS");
            if (string.IsNullOrWhiteSpace(root))
                root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenEmpires", "AndroidTools");

            return new AndroidTools
            {
                sdk = GetEnv("OPENEMPIRES_ANDROID_SDK", Path.Combine(root, "SDK")),
                ndk = GetEnv("OPENEMPIRES_ANDROID_NDK", Path.Combine(root, "NDK")),
                jdk = GetEnv("OPENEMPIRES_ANDROID_JDK", Path.Combine(root, "OpenJDK")),
            };
        }

        /// <summary>
        /// Unity 6000.5 expects NDK r27c, JDK 17.0.18+8 and an Android SDK. The Android
        /// player module installs none of them by itself. When the tools are not embedded,
        /// point Unity's external-tool preferences (EditorPrefs keys read by
        /// UnityEditor.Android.AndroidRoot) and environment variables at the user-writable
        /// tool directory. Existing embedded tools are left alone.
        /// </summary>
        private static void ConfigureExternalAndroidTools()
        {
            var tools = ResolveAndroidTools();
            bool embeddedSdk = Directory.Exists(Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer", "SDK"));

            if (!embeddedSdk && Directory.Exists(Path.Combine(tools.sdk, "platforms")))
            {
                Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", tools.sdk);
                Environment.SetEnvironmentVariable("ANDROID_HOME", tools.sdk);
                EditorPrefs.SetString("AndroidSdkRoot", tools.sdk);
                EditorPrefs.SetBool("SdkUseEmbedded", false);
                Debug.Log("[AndroidBuild] External SDK configured: " + tools.sdk);
            }

            if (File.Exists(Path.Combine(tools.ndk, "source.properties")))
            {
                Environment.SetEnvironmentVariable("ANDROID_NDK_ROOT", tools.ndk);
                Environment.SetEnvironmentVariable("ANDROID_NDK_HOME", tools.ndk);
                EditorPrefs.SetString("AndroidNdkRootR27C", tools.ndk);
                EditorPrefs.SetBool("NdkUseEmbedded", false);
                Debug.Log("[AndroidBuild] External NDK r27c configured: " + tools.ndk);
            }

            if (File.Exists(Path.Combine(tools.jdk, "bin", "java.exe")))
            {
                Environment.SetEnvironmentVariable("JAVA_HOME", tools.jdk);
                EditorPrefs.SetString("Jdk17.0.18+8Path", tools.jdk);
                EditorPrefs.SetBool("JdkUseEmbedded", false);
                Debug.Log("[AndroidBuild] External OpenJDK configured: " + tools.jdk);
            }
        }

        private static void ApplySettings()
        {
            ConfigureExternalAndroidTools();

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                Debug.LogWarning("[AndroidBuild] SwitchActiveBuildTarget(Android) returned false.");

            PlayerSettings.companyName = "OpenEmpires";
            PlayerSettings.productName = Refined ? (ArtM04 ? "Valle del Fresno M04" : "Valle del Fresno M03") : Valley ? "Open Empires Valley" : ProjectName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleIdentifier);
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = VersionCode;

            // ARM64 + IL2CPP (mirrors the project's existing Android player settings, set again so
            // a checkout with different local settings still produces the M01 build).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            PlayerSettings.Android.useCustomKeystore = false;

            // Landscape only.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.useAnimatedAutorotation = false;

            // URP is already the active pipeline (Mobile_RPAsset for the Android quality level).
            // OpenGL ES 3 is the widest-compatibility URP graphics API on BlueStacks/Android;
            // avoid Vulkan for the first milestone.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.Android.forceInternetPermission = true;

            // APK (not AAB) for sideloading, signed with the development keystore if present.
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            string keystore = Environment.GetEnvironmentVariable("OPENEMPIRES_KEYSTORE");
            if (string.IsNullOrWhiteSpace(keystore))
                keystore = Path.Combine(RepoRoot, "tools", "keystore", "openempires-dev.keystore");
            else if (!Path.IsPathRooted(keystore))
                keystore = Path.GetFullPath(Path.Combine(RepoRoot, keystore));

            if (File.Exists(keystore))
            {
                string keystorePass = GetEnv("OPENEMPIRES_KEYSTORE_PASS", "openempires");
                string keyalias = GetEnv("OPENEMPIRES_KEYALIAS", "openempires");
                string keyaliasPass = GetEnv("OPENEMPIRES_KEYALIAS_PASS", keystorePass);

                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = keyalias;
                PlayerSettings.Android.keyaliasPass = keyaliasPass;
            }
            else
            {
                Debug.LogWarning("[AndroidBuild] Dev keystore not found at " + keystore +
                                 "; the APK will be signed with Unity's built-in debug keystore. Run tools/build-android.ps1 to create it.");
            }

            AssetDatabase.SaveAssets();
        }

        private static string DescribeSigning()
        {
            if (PlayerSettings.Android.useCustomKeystore)
            {
                string name = PlayerSettings.Android.keystoreName;
                return "custom keystore=" + name + " alias=" + PlayerSettings.Android.keyaliasName + " (password hidden)";
            }
            return "Unity debug keystore";
        }

        private static string DescribeReport(BuildReport report)
        {
            if (report == null) return "No build report.";
            var s = report.summary;
            var sb = new StringBuilder();
            sb.Append("result=").Append(s.result);
            sb.Append(" errors=").Append(s.totalErrors);
            sb.Append(" warnings=").Append(s.totalWarnings);
            sb.Append(" size=").Append(s.totalSize);
            sb.Append(" duration=").Append(s.totalTime);
            sb.Append(" output=").Append(s.outputPath);
            return sb.ToString();
        }

        private static void WriteBuildResult(BuildReport report, string apkPath, bool development, bool ok)
        {
            try
            {
                var s = report != null ? report.summary : default;
                var sb = new StringBuilder();
                sb.Append("{\n");
                sb.Append("  \"result\": \"").Append(ok ? "Succeeded" : (report != null ? s.result.ToString() : "NoReport")).Append("\",\n");
                sb.Append("  \"timestampUtc\": \"").Append(DateTime.UtcNow.ToString("o")).Append("\",\n");
                sb.Append("  \"unityVersion\": \"").Append(Application.unityVersion).Append("\",\n");
                sb.Append("  \"apkPath\": \"").Append(Escape(apkPath)).Append("\",\n");
                sb.Append("  \"apkExists\": ").Append(File.Exists(apkPath) ? "true" : "false").Append(",\n");
                sb.Append("  \"apkBytes\": ").Append(File.Exists(apkPath) ? new FileInfo(apkPath).Length : 0).Append(",\n");
                sb.Append("  \"development\": ").Append(development ? "true" : "false").Append(",\n");
                sb.Append("  \"bundleIdentifier\": \"").Append(BundleIdentifier).Append("\",\n");
                sb.Append("  \"versionName\": \"").Append(VersionName).Append("\",\n");
                sb.Append("  \"versionCode\": ").Append(VersionCode).Append(",\n");
                sb.Append("  \"scriptingBackend\": \"").Append(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)).Append("\",\n");
                sb.Append("  \"targetArchitectures\": \"").Append(PlayerSettings.Android.targetArchitectures).Append("\",\n");
                sb.Append("  \"signing\": \"").Append(Escape(DescribeSigning())).Append("\",\n");
                sb.Append("  \"graphicsApi\": \"OpenGLES3\",\n");
                sb.Append("  \"renderPipeline\": \"").Append(Escape(SafePipelineName())).Append("\",\n");
                sb.Append("  \"androidQualityLevel\": 0,\n");
                sb.Append("  \"androidQualityName\": \"").Append(Escape(SafeAndroidQualityName())).Append("\",\n");
                sb.Append("  \"totalErrors\": ").Append(report != null ? s.totalErrors : 0).Append(",\n");
                sb.Append("  \"totalWarnings\": ").Append(report != null ? s.totalWarnings : 0).Append(",\n");
                sb.Append("  \"totalTimeSeconds\": ").Append(report != null ? s.totalTime.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "0").Append("\n");
                sb.Append("}\n");

                string path = Path.Combine(RepoRoot, "logs", "build-result.json");
                File.WriteAllText(path, sb.ToString());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AndroidBuild] Could not write build-result.json: " + e.Message);
            }
        }

        private static string SafePipelineName()
        {
            try
            {
                // Android defaults to quality level 0 ("Mobile"). QualitySettings.current
                // in the Editor reflects the PC quality level, so report the pipeline that
                // the Android player will actually use.
                var androidRp = QualitySettings.GetRenderPipelineAssetAt(0);
                var rp = androidRp != null ? androidRp : GraphicsSettings.currentRenderPipeline;
                return rp != null ? rp.name : "Built-in";
            }
            catch
            {
                return "Unknown";
            }
        }

        private static string SafeAndroidQualityName()
        {
            try
            {
                var names = QualitySettings.names;
                return names != null && names.Length > 0 ? names[0] : "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private static string Escape(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string GetEnv(string name, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static bool GetBool(string name, bool fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            value = value.Trim().ToLowerInvariant();
            return value == "1" || value == "true" || value == "yes";
        }
    }
}
