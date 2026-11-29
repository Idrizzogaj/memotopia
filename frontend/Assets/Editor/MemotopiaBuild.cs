#if UNITY_IOS
using UnityEditor;
using UnityEngine;
using UnityEditor.Build.Reporting;
using System.Linq;
using System.IO;
using UnityEditor.iOS.Xcode;

public class MemotopiaBuild
{
    public static void BuildIOS()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.retention.memotopia");
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.iOS.appleDeveloperTeamID = "E838WX6KF8";
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.bundleVersion = "2.1.0";
        PlayerSettings.iOS.buildNumber = "2026102504";

        ReactionAssetImporter.Repair();
        SaysNativeValidation.Validate();
        MajorSystemValidation.Validate();
        ChainValidation.ValidateLogic();
        ChallengeSprintValidation.Run();
        AchievementValidation.Validate();
        FlowValidation.Validate();

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && !s.path.EndsWith("/SplashScene.unity"))
            .Select(s => s.path)
            .ToArray();

        BuildPlayerOptions options = new BuildPlayerOptions();
        options.scenes = scenes;
        options.locationPathName = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ios-build/IzFreshBuild"));
        options.target = BuildTarget.iOS;
        // Package player data without changing texture formats or CPU-readable picture data.
        options.options = BuildOptions.CompressWithLz4HC;

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("iOS build failed: " + report.summary.result);
        }

        ConfigureXcodeExport(options.locationPathName);
    }

    public static void ConfigureXcodeExport(string path)
    {
        string projectPath = PBXProject.GetPBXProjectPath(path);
        var project = new PBXProject();
        project.ReadFromFile(projectPath);
        foreach (string target in new[] { project.GetUnityMainTargetGuid(), project.GetUnityFrameworkTargetGuid() })
        {
            // Unity 2019 emits a 32-bit flag that current Xcode rejects for arm64.
            project.UpdateBuildProperty(target, "OTHER_CFLAGS", null, new[] { "-mno-thumb" });
            // Old IL2CPP delegate code fails under current Clang's strict aliasing.
            project.SetBuildProperty(target, "GCC_STRICT_ALIASING", "NO");
            project.SetBuildProperty(target, "ENABLE_BITCODE", "NO");
            project.SetBuildProperty(target, "IPHONEOS_DEPLOYMENT_TARGET", "15.0");
        }
        string privacySource = Path.Combine(Application.dataPath, "Editor/PrivacyInfo.xcprivacy");
        string privacyPath = Path.Combine(path, "PrivacyInfo.xcprivacy");
        File.Copy(privacySource, privacyPath, true);
        string privacyGuid = project.FindFileGuidByProjectPath("PrivacyInfo.xcprivacy");
        if (string.IsNullOrEmpty(privacyGuid)) privacyGuid = project.AddFile("PrivacyInfo.xcprivacy", "PrivacyInfo.xcprivacy");
        project.AddFileToBuild(project.GetUnityMainTargetGuid(), privacyGuid);
        project.AddFileToBuild(project.GetUnityFrameworkTargetGuid(), privacyGuid);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "UserNotifications.framework", false);
        string entitlementsName=project.GetBuildPropertyForAnyConfig(project.GetUnityMainTargetGuid(),"CODE_SIGN_ENTITLEMENTS");
        if(string.IsNullOrEmpty(entitlementsName))entitlementsName="Memotopia.entitlements";
        string entitlementsPath=Path.Combine(path,entitlementsName);
        var entitlements=new PlistDocument();if(File.Exists(entitlementsPath))entitlements.ReadFromFile(entitlementsPath);
        entitlements.root.SetString("aps-environment","development");
        entitlements.WriteToFile(entitlementsPath);
        project.SetBuildProperty(project.GetUnityMainTargetGuid(),"CODE_SIGN_ENTITLEMENTS",entitlementsName);
        project.AddCapability(project.GetUnityMainTargetGuid(),PBXCapabilityType.PushNotifications,entitlementsName);
        project.WriteToFile(projectPath);

        // The app only uses standard (exempt) encryption: HTTPS and receipt signature checks. This key answers the
        // export compliance question for every upload, so App Store Connect does not ask each time.
        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        plist.WriteToFile(plistPath);

        string symbolsPath = Path.Combine(path, "process_symbols.sh");
        // The Unity 2019 uploader crashes under Xcode 26. Xcode still produces dSYMs.
        File.WriteAllText(symbolsPath, "#!/bin/sh\necho 'Skipping legacy Unity symbol uploader; Xcode dSYMs retained.'\nexit 0\n");
    }
}
#endif
