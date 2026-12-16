using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectWideActionsBuildFix : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    const string ConfigKey = "com.unity.input.settings.actions";
    const string CopyPath = "Assets/Settings/InputSystem_Actions_Build.asset";

    public int callbackOrder => 100;

    public void OnPreprocessBuild(BuildReport report)
    {
        Cleanup();
        if (!EditorBuildSettings.TryGetConfigObject(ConfigKey, out InputActionAsset actions) || actions == null) return;

        InputActionAsset copy = Object.Instantiate(actions);
        copy.name = actions.name;
        typeof(InputActionAsset).GetField("m_IsProjectWide", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(copy, true);
        AssetDatabase.CreateAsset(copy, CopyPath);

        var preloaded = new List<Object>(PlayerSettings.GetPreloadedAssets());
        preloaded.Add(copy);
        PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
    }

    public void OnPostprocessBuild(BuildReport report) => Cleanup();

    static void Cleanup()
    {
        var copy = AssetDatabase.LoadAssetAtPath<InputActionAsset>(CopyPath);
        if (copy == null) return;

        var preloaded = new List<Object>(PlayerSettings.GetPreloadedAssets());
        if (preloaded.RemoveAll(o => o == copy) > 0) PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
        AssetDatabase.DeleteAsset(CopyPath);
        AssetDatabase.SaveAssets();
    }
}
