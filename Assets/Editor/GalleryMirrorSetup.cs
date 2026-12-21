using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using VRC.SDK3.Components;
using V = UnityEngine.Vector3;
using Object = UnityEngine.Object;

public static class GalleryMirrorSetup
{
    const string Gallery = "Garden/GalleryMirror";
    const string Button = "Models/LookingGlass";
    const string Dir = "Assets/Season/";

    static Material Finish(string path)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+path+".mat");
        if(m)return m;
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Dir+path+".shader");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Missing shader "+path);
        m=new Material(shader);
        AssetDatabase.CreateAsset(m,Dir+path+".mat");
        return m;
    }

    // One-time installation. Keep the scene self-contained even without the SDK samples folder.
    public static void Install()
    {
        var scene=EditorSceneManager.OpenScene(Dir+"Scenes/Season.unity");
        if(Object.FindObjectOfType<GalleryMirrorSwitch>())throw new Exception("Mirror already installed");
        var root=new GameObject("Gallery Mirror").transform;
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");
        var plane=Object.Instantiate(source,root);
        plane.name="Courtyard Reflection";
        plane.SetActive(false);
        Object.DestroyImmediate(plane.GetComponent<BoxCollider>());
        plane.transform.localPosition=new V(0,2.31f,-.43f);
        plane.transform.localScale=new V(7.6f,4.7f,1);
        var surface=Finish(Gallery);
        plane.GetComponent<Renderer>().sharedMaterial=surface;
        var reflection=plane.GetComponent<VRCMirrorReflection>();
        reflection.m_ReflectLayers=LayerMask.GetMask("Player","MirrorReflection");
        reflection.cameraClearFlags=MirrorClearFlags.SolidColor;
        reflection.customClearColor=Color.clear;
        var settings=new SerializedObject(reflection);
        settings.FindProperty("customShader").objectReferenceValue=surface.shader;
        settings.ApplyModifiedPropertiesWithoutUndo();

        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+Button+".fbx");
        var mesh=model.GetComponentInChildren<MeshFilter>().sharedMesh;
        Debug.Log("SEASON button "+mesh.bounds+" finishes "+string.Join(",",mesh.uv.Select(v=>v.x).Distinct().Take(10)));
        if(mesh.bounds.size.y<.32f || mesh.bounds.size.y>.4f || mesh.subMeshCount!=1)
            throw new Exception("Unexpected mirror model bounds or material slots: "+mesh.subMeshCount);
        var stand=new GameObject("Looking Glass");
        stand.transform.SetParent(root,false);
        stand.transform.localPosition=new V(.505f,.835f-mesh.bounds.min.y,-.97f);
        stand.transform.localRotation=Quaternion.Euler(0,14,0);
        stand.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=stand.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.sharedMaterial=Finish(Button);
        var hit=stand.AddComponent<BoxCollider>();
        hit.center=mesh.bounds.center;
        hit.size=mesh.bounds.size;
        var control=stand.AddUdonSharpComponent<GalleryMirrorSwitch>();
        control.mirror=plane;
        UdonSharpEditorUtility.CopyProxyToUdon(control);
        var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(control);
        backing.interactText="开关庭院镜 · 仅自己";
        backing.proximity=2.2f;
        EditorUtility.SetDirty(backing);
        EditorUtility.SetDirty(control);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Failed to save gallery");
        Debug.Log("SEASON MIRROR INSTALLED");
        SeasonStage.Preview();
    }
}
