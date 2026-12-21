using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;
using VRC.SDK3.Editor;
using VRC.Editor;
using VRC.Core;
using VRC.SDKBase;
using VRC.SDKBase.Editor.Validation;

// Orthographic sunlight depth for the fixed courtyard. No extra shadow cameras in VR.
public static class CourtyardLighting
{
    const int Size=1024;
    const string Path="Assets/Season/Garden/Sunlight.png";
    static V Project(V v)
    {
        return new V((v.x+.61f*v.y+12)*Size/24,(v.z+.38f*v.y+12)*Size/24,v.y);
    }
    static void Raster(float[] map,V a,V b,V c)
    {
        V u=b-a,v=c-a;
        float det=u.x*v.y-u.y*v.x;
        if(Abs(det)<.001f)return;
        int x0=Max(0,FloorToInt(Min(a.x,Min(b.x,c.x))));
        int y0=Max(0,FloorToInt(Min(a.y,Min(b.y,c.y))));
        int x1=Min(Size,CeilToInt(Max(a.x,Max(b.x,c.x))));
        int y1=Min(Size,CeilToInt(Max(a.y,Max(b.y,c.y))));
        for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
        {
            float px=x+.5f-a.x,py=y+.5f-a.y;
            float s=(px*v.y-py*v.x)/det,t=(py*u.x-px*u.y)/det;
            if(s<0 || t<0 || s+t>1)continue;
            int id=x+y*Size;
            map[id]=Max(map[id],a.z+s*u.z+t*v.z);
        }
    }
    public static void Bake()
    {
        EditorSceneManager.OpenScene("Assets/Season/Scenes/Season.unity");
        var depth=new float[Size*Size];
        foreach(var mf in GameObject.Find("Season Courtyard").GetComponentsInChildren<MeshFilter>())
        {
            if(mf.name=="Mountains" || mf.name=="Petals") continue;
            Mesh mesh=mf.sharedMesh;
            var p=mesh.vertices;
            var idx=mesh.triangles;
            for(int i=0;i<p.Length;i++)p[i]=Project(mf.transform.TransformPoint(p[i]));
            for(int i=0;i<idx.Length;i+=3)Raster(depth,p[idx[i]],p[idx[i+1]],p[idx[i+2]]);
        }
        var px=new Color32[Size*Size];
        for(int i=0;i<px.Length;i++)
            px[i]=new Color32((byte)Clamp(RoundToInt(depth[i]*31.875f),0,255),0,0,255);
        var tex=new Texture2D(Size,Size,TextureFormat.RGB24,false,true);
        tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(Path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(Path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(Path);
        imp.sRGBTexture=false;
        imp.mipmapEnabled=false;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        var platform=imp.GetPlatformTextureSettings("Standalone");
        platform.overridden=true;
        platform.format=TextureImporterFormat.R8;
        imp.SetPlatformTextureSettings(platform);
        imp.SaveAndReimport();
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Season/Garden/Season.mat");
        var shade=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        if(!shade)throw new System.Exception("Sunlight texture import failed");
        mat.SetTexture("_Shade",shade);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        SeasonStage.Preview();
    }
    public static void Export()
    {
        SeasonStage.Preview();
        EditorSceneManager.OpenScene("Assets/Season/Scenes/Season.unity");
        EnvConfig.ConfigurePlayerSettings();
        VRC_SdkBuilder.shouldBuildUnityPackage=false;
        VRC_SdkBuilder.PreBuildBehaviourPackaging();
        if(!VRC_SdkBuilder.RunExportSceneResource()) throw new System.Exception("Build failed");
        Debug.Log("SEASON SDK EXPORT "+VRC_SdkBuilder.GetLastUrl());
    }
}
