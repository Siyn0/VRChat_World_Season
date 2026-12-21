using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class BuildSeasonDial
{
    const string Dir = "Assets/Season/Models/SeasonDial/";
    const string Prefab = Dir + "SeasonDial.prefab";
    static Material Mat(string name, Shader shader)
    {
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Shader "+name);
        var path = Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m,path); }
        return m;
    }
    static Texture2D Tex(string name,bool srgb)
    {
        var path=Dir+name+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture=srgb;
        imp.maxTextureSize=2048;
        imp.alphaSource=srgb?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency=false;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
        imp.anisoLevel=8;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var color=Tex("Dial",true);
        var mask=Tex("Finish",false);
        var opaque=Mat("SeasonEnamel",Shader.Find("Standard"));
        opaque.mainTexture=color;
        opaque.SetTexture("_MetallicGlossMap",mask);
        opaque.EnableKeyword("_METALLICGLOSSMAP");
        opaque.SetFloat("_GlossMapScale",.89f);
        opaque.SetFloat("_Glossiness",.5f);
        opaque.SetFloat("_Metallic",.38f);
        EditorUtility.SetDirty(opaque);
        var glass=Mat("Crystal",AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Crystal.shader"));
        var path=Dir+"SeasonDial.fbx";
        var model=(ModelImporter)AssetImporter.GetAtPath(path);
        model.importAnimation=false;
        model.importCameras=false;
        model.importLights=false;
        model.importTangents=ModelImporterTangents.None;
        model.materialImportMode=ModelImporterMaterialImportMode.None;
        model.SaveAndReimport();
        AssetDatabase.SaveAssets();
        var input=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        var filters=input.GetComponentsInChildren<MeshFilter>();
        Vector3 P(string n)=>filters.Single(f=>f.name==n).transform.position;
        var dialCenter=P("Calendar");
        var forward=(P("Spring")-P("Autumn")).normalized;
        var up=(P("Crystal")-dialCenter).normalized;
        Debug.Log("DIAL BASIS F="+forward.ToString("F4")+" U="+up.ToString("F4")+" R="+(P("Summer")-P("Winter")).normalized);
        var target=Quaternion.Euler(-25,0,0);
        input.transform.rotation=target*Quaternion.Inverse(Quaternion.LookRotation(forward,up))*input.transform.rotation;
        if (P("Summer").x<0 || P("Crown").x<0) throw new Exception("Mirrored model");
        var root=new GameObject("SeasonDial");
        foreach(var f in filters)
        {
            var t=f.transform;
            var pivot=new GameObject(t.name).transform;
            pivot.SetParent(root.transform,false);
            pivot.position=t.position;
            pivot.rotation=f.name=="Pedestal"?Quaternion.identity:target;
            var mesh=new GameObject("Geometry").transform;
            mesh.position=t.position;
            mesh.rotation=t.rotation;
            mesh.localScale=t.lossyScale;
            mesh.SetParent(pivot,true);
            mesh.gameObject.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
            var r=mesh.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=f.name=="Crystal"?glass:opaque;
            if (f.name=="Crystal") r.shadowCastingMode=ShadowCastingMode.Off;
        }
        Object.DestroyImmediate(input);
        PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Check();
    }
    public static void Check()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var root=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        var meshes=root.GetComponentsInChildren<MeshFilter>();
        var rs=root.GetComponentsInChildren<MeshRenderer>();
        var bounds=rs[0].bounds;
        int tris=0;
        foreach(var r in rs)
        {
            bounds.Encapsulate(r.bounds);
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            if (!r.sharedMaterial || !r.sharedMaterial.shader.isSupported || ShaderUtil.ShaderHasError(r.sharedMaterial.shader)
                || mesh.subMeshCount!=1 || mesh.uv.Length!=mesh.vertexCount || mesh.normals.Length!=mesh.vertexCount)
                throw new Exception("Invalid mesh or material on "+r.transform.parent.name);
            tris+=mesh.triangles.Length/3;
            Debug.Log("DIAL MESH "+r.transform.parent.name+" at "+r.transform.parent.position.ToString("F4"));
        }
        Debug.Log("DIAL BOUNDS "+bounds.size.ToString("F4")+" min="+bounds.min.ToString("F4")+" tris="+tris);
        if(meshes.Length!=18 || rs.Select(r=>r.sharedMaterial).Distinct().Count()!=2 ||
           Mathf.Abs(bounds.min.y)>.001 || Mathf.Abs(bounds.size.x-.474f)>.01)
            throw new Exception("Invalid dial assembly");
        var h=root.transform.Find("Hand");
        if(!h || Vector3.Angle(h.up,root.transform.Find("Crystal").position-root.transform.Find("Calendar").position)>.05f)
            throw new Exception("Axis alignment");
        foreach(Transform g in root.transform)
        {
            if(!g.name.StartsWith("Gear"))continue;
            var mr=g.GetComponentInChildren<MeshRenderer>();
            var initial=g.localRotation;
            for(int i=0;i<8;i++){
                g.localRotation=initial*Quaternion.Euler(0,i*45f,0);
                if((mr.bounds.center-g.position).magnitude>.002f)throw new Exception("Gear eccentricity "+g.name);
            }
            g.localRotation=initial;
        }
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.74f,.8f,.91f);
        var cam=new GameObject("Inspection").AddComponent<Camera>();
        cam.transform.position=new Vector3(.29f,.8f,-.95f);
        cam.transform.LookAt(new Vector3(.012f,.127f,0));
        cam.fieldOfView=24;
        cam.nearClipPlane=.01f;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.075f,.12f,.16f);
        void LightAt(Vector3 pos,float power,Color color)
        {
            var l=new GameObject().AddComponent<Light>(); l.type=LightType.Directional;
            l.intensity=power; l.color=color;
            l.transform.position=pos; l.transform.LookAt(Vector3.zero);
        }
        LightAt(new Vector3(-.42f,.9f,-.52f),1.22f,new Color(1,.94f,.85f));
        LightAt(new Vector3(.61f,.51f,.1f),.62f,new Color(.8f,.93f,1));
        var rt=new RenderTexture(1120,920,24);
        rt.antiAliasing=4;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); image.Apply();
        File.WriteAllBytes("Logs/Dial/Unity.png",image.EncodeToPNG());
        RenderTexture.active=null;
        cam.targetTexture=null;
        rt.Release();
        Debug.Log("DIAL PASS");
    }
}
