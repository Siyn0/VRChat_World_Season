using UnityEngine;
using UnityEditor;
using UdonSharp;
using UdonSharp.Compiler;

public static class SeasonPrograms
{
    public static void Compile()
    {
        foreach (string name in new[] { "SeasonClock", "SeasonControl", "GalleryMirrorSwitch" })
        {
            string path = "Assets/Season/Udon/" + name;
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path + ".asset")) continue;
            var program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>(path + ".cs");
            AssetDatabase.CreateAsset(program, path + ".asset");
            AssetDatabase.ImportAsset(path + ".asset");
        }
        AssetDatabase.SaveAssets();
        UdonSharpCompilerV1.CompileSync();
        if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError()) throw new System.Exception("Udon compile failed");
        AssetDatabase.SaveAssets();
        Debug.Log("SEASON PROGRAMS OK");
    }
}
