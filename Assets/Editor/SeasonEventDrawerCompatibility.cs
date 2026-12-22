using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

// Worlds 3.10.6 repeatedly tries to replace the UnityEvent drawer using a
// dictionary removed from this editor. Keep Unity's built-in drawer instead.
internal static class SeasonEventDrawerCompatibility
{
    [DidReloadScripts(-1000)]
    private static void KeepNativeDrawer()
    {
        if (Application.unityVersion != "2022.3.62f1c1") return;

        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var utility = typeof(Editor).Assembly.GetType("UnityEditor.ScriptAttributeUtility");
        if (utility?.GetField("s_DrawerTypeForType", flags) != null) return;

        var handler = Type.GetType("Merlin.EasyEventEditorHandler, UdonSharp.Editor");
        if (handler == null) return;
        var sdk = UnityEditor.PackageManager.PackageInfo.FindForAssembly(handler.Assembly);
        if (sdk?.name != "com.vrchat.worlds" || sdk.version != "3.10.6") return;

        // Only skip the automatic patch in this domain. Do not change EditorPrefs.
        var applied = handler.GetField("patchApplied", flags);
        if (applied?.FieldType == typeof(bool)) applied.SetValue(null, true);
    }
}
