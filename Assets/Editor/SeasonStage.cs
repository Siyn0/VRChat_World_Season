using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UdonSharpEditor;
using VRC.SDKBase;
using VRC.SDK3.Components;
using V = UnityEngine.Vector3;
using Object = UnityEngine.Object;

// Initial integration of the P0 scene. Never replace a hand-edited courtyard.
public static class SeasonStage
{
    const string ScenePath = "Assets/Season/Scenes/Season.unity";
    const string Dir = "Assets/Season/Garden/";
    static readonly string[] Marks = {"Spring","Summer","Autumn","Winter"};
    static readonly string[] Hints = {"春分 · 樱花","夏至 · 青叶","秋分 · 红枫","冬至 · 初雪","暂停 / 继续四季循环","开关音乐 · 仅自己"};
    static Transform garden;
    static Transform Node(string name,Transform parent,V pos)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        return go.transform;
    }
    static BoxCollider Solid(string name,V p,V size)
    {
        var go=Node(name,garden,p).gameObject;
        go.layer=LayerMask.NameToLayer("Environment");
        var box=go.AddComponent<BoxCollider>();
        box.size=size;
        return box;
    }
    static void Boundaries()
    {
        Solid("Walkable terrace",new V(0,-.15f,0),new V(20,.3f,20));
        Solid("Instrument table",new V(0,.413f,-.93f),new V(1.16f,.826f,.63f));
        var tree=Node("Main tree",garden,new V(-.1f,1.44f,4.8f)).gameObject.AddComponent<CapsuleCollider>();
        tree.height=3; tree.radius=.54f;
        var border=Node("Tree bed",garden,new V(0,.104f,4.8f)).gameObject.AddComponent<MeshCollider>();
        var cylinder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        border.sharedMesh=cylinder.GetComponent<MeshFilter>().sharedMesh;
        border.transform.localScale=new V(4.36f,.112f,4.36f);
        Object.DestroyImmediate(cylinder);
        foreach(int s in new[]{-1,1})
        {
            Solid("Garden rail",new V(9.85f*s,.6f,0),new V(.3f,1.2f,20));
            Solid("Garden rail",new V(0,.6f,9.85f*s),new V(20,1.2f,.3f));
            Solid("Lotus pond",new V(3.75f*s,.16f,2.6f),new V(3.47f,.32f,6.38f));
            Solid("Bench",new V(8.42f*s,.243f,1.46f),new V(.62f,.486f,2.52f));
            Solid("Bench back",new V(8.69f*s,.72f,1.46f),new V(.08f,.5f,2.46f));
            foreach(float h in new[]{-1.4214f,1.4214f})
                foreach(float d in new[]{-1.4214f,1.4214f})
                    Solid("Pillar",new V(s*7.66f+h,1.4f,1.46f+d),new V(.23f,2.8f,.23f));
            foreach(float zz in new[]{-5.8f,-1.1f,2.1f,7f})
                Solid("Stone lamp",new V(2.31f*s,.76f,zz),new V(.47f,1.52f,.47f));
            foreach(float zz in new[]{-.55f,3.47f})
                Solid("Stone lamp",new V(5.57f*s,.76f,zz),new V(.47f,1.52f,.47f));
            foreach(var p in new[]{new V(7.4f*s,1,7.5f),new V(7.6f*s,1,-5.7f),new V(4.2f*s,1,-8.7f)})
                Solid("Tree trunk",p,new V(.76f,2,.76f));
        }
    }
    static AudioSource Audio(Transform parent,string clip,float gain,bool loop)
    {
        string path="Assets/Season/Audio/"+clip+".wav";
        var imp=(AudioImporter)AssetImporter.GetAtPath(path);
        var settings=imp.defaultSampleSettings;
        settings.loadType=loop?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat=AudioCompressionFormat.Vorbis;
        settings.quality=.8f;
        imp.defaultSampleSettings=settings;
        imp.SaveAndReimport();
        var sound=Node(clip,parent,V.zero).gameObject.AddComponent<AudioSource>();
        sound.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        sound.volume=gain;
        sound.playOnAwake=loop;
        sound.loop=loop;
        sound.spatialBlend=loop?0:1;
        sound.minDistance=.7f;
        sound.maxDistance=7;
        var spatial=sound.gameObject.AddComponent<VRCSpatialAudioSource>();
        spatial.EnableSpatialization=!loop;
        spatial.Near=.65f;
        spatial.Far=7;
        spatial.Gain=0;
        return sound;
    }
    static void Control(Transform pivot,SeasonClock clock,int n,V offset,V size)
    {
        var t=Node("Switch "+n,pivot,offset);
        t.gameObject.AddComponent<BoxCollider>().size=size;
        var control=t.gameObject.AddUdonSharpComponent<SeasonControl>();
        control.index=n;
        control.clock=clock;
        UdonSharpEditorUtility.CopyProxyToUdon(control);
        var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(control);
        udon.InteractionText=Hints[n];
        udon.proximity=2.2f;
        EditorUtility.SetDirty(udon);
    }
    static Renderer Miniature(Transform dial,Material paint)
    {
        var filter=dial.Find("Garden/Geometry").GetComponent<MeshFilter>();
        Mesh mesh=Object.Instantiate(filter.sharedMesh);
        mesh.name="Miniature";
        var uv=mesh.uv;
        var colors=new Color32[uv.Length];
        var normals=mesh.normals;
        for(int i=0;i<uv.Length;i++)
        {
            int j=Mathf.RoundToInt((uv[i].x*2048-24)/30)+7*Mathf.RoundToInt(((1-uv[i].y)*2048-24)/30);
            bool petals=j==10||j==15||j==16;
            Color col=petals?Color.white:j==17?new Color(.41f,.22f,.14f):j==18||j==7||j==11?new Color(.2f,.65f,.52f):new Color(1,.86f,.51f);
            col*=.9f+.25f*filter.transform.TransformDirection(normals[i]).y;
            col.a=1;
            colors[i]=col;
            uv[i]=new Vector2(petals?8:0,j==10?.71f:j==15?.16f:1);
        }
        mesh.colors32=colors;
        mesh.uv=uv;
        string path=Dir+"Miniature.asset";
        var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(prior)EditorUtility.CopySerialized(mesh,prior);
        else AssetDatabase.CreateAsset(mesh,path);
        filter.sharedMesh=prior?prior:mesh;
        var renderer=filter.GetComponent<Renderer>();
        renderer.sharedMaterial=paint;
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        return renderer;
    }
    static Transform Model(string file,V pos)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Season/Models/"+file),garden);
        go.transform.localPosition=pos;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go.transform;
    }
    public static void Build()
    {
        SeasonPrograms.Compile();
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var floor=GameObject.Find("P0 Test Floor");
        if(!floor || GameObject.Find("Season Courtyard"))throw new Exception("Expected P0 scene");
        Object.DestroyImmediate(floor);
        garden=Node("Season Courtyard",null,V.zero);
        var shader=Shader.Find("Season/Courtyard");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Garden shader failed");
        var paint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Season.mat");
        if(!paint){
            paint=new Material(shader);
            AssetDatabase.CreateAsset(paint,Dir+"Season.mat");
        }
        var surfaces=new List<Renderer>();
        foreach(string name in new[]{"Terrace","Orchard","Pavilions","Petals","Mountains"})
        {
            var go=Node(name,garden,V.zero).gameObject;
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+name+".grove");
            if(!mesh)throw new Exception("Missing "+name);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=paint;
            r.shadowCastingMode=ShadowCastingMode.Off;
            surfaces.Add(r);
            Debug.Log("SEASON "+name+" tris="+mesh.triangles.Length/3);
        }
        Boundaries();
        var dial=Model("SeasonDial/SeasonDial.prefab",new V(0,.836f,-.93f));
        var furin=Model("Furin.fbx",new V(-.515f,1.424f,-.965f));
        surfaces.Add(Miniature(dial,paint));
        var clock=Node("Season Clock",garden,V.zero).gameObject.AddUdonSharpComponent<SeasonClock>();
        clock.hand=dial.Find("Hand");
        clock.crown=dial.Find("Crown");
        clock.seals=Marks.Select(n=>dial.Find(n)).ToArray();
        clock.gears=Enumerable.Range(1,7).Select(i=>dial.Find("Gear"+i+(i%2==1?"_14":"_18"))).ToArray();
        clock.seasonalMeshes=surfaces.ToArray();
        clock.paper=furin.GetComponentsInChildren<Transform>().First(t=>t.name=="Tanzaku");
        clock.clapper=furin.GetComponentsInChildren<Transform>().First(t=>t.name=="Clapper");
        clock.music=Audio(garden,"FourSeasons",.22f,true);
        clock.mechanism=Audio(dial,"Escapement",.34f,false);
        clock.bell=Audio(furin,"Porcelain",.24f,false);
        UdonSharpEditorUtility.CopyProxyToUdon(clock);
        for(int i=0;i<4;i++)Control(clock.seals[i],clock,i,V.up*.013f,new V(.093f,.035f,.094f));
        Control(clock.crown,clock,4,V.right*.034f,new V(.073f,.081f,.077f));
        Control(furin,clock,5,V.down*.16f,new V(.15f,.36f,.14f));
        var light=Object.FindObjectOfType<Light>();
        light.transform.rotation=Quaternion.Euler(48,139,0);
        light.color=new Color(1,.93f,.81f);
        light.intensity=1.08f;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.78f,.8f,.91f);
        RenderSettings.fog=false;
        var cam=Camera.main;
        cam.transform.rotation=Quaternion.Euler(5,0,0);
        cam.nearClipPlane=.025f;
        cam.farClipPlane=400;
        cam.fieldOfView=58;
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
        Preview();
    }
    public static void Preview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var descriptor=Object.FindObjectOfType<VRCSceneDescriptor>();
        Physics.SyncTransforms();
        if(!Physics.Raycast(descriptor.spawns[0].position,V.down,out var hit,.25f) || hit.collider.name!="Walkable terrace")
            throw new Exception("Unsafe spawn");
        var clock=Object.FindObjectOfType<SeasonClock>();
        if(!clock || !clock.paper || !clock.music.clip || clock.gears.Any(g=>!g) || clock.seasonalMeshes.Length!=6)
            throw new Exception("Clock references");
        var controls=Object.FindObjectsOfType<SeasonControl>();
        if(controls.Length!=6)throw new Exception("Control count");
        foreach(var b in controls)
        {
            V eye=new V(b.index==5?-.24f:0,1.58f,-1.83f);
            if(!Physics.Raycast(eye,b.transform.position-eye,out var press,2.2f) || press.transform!=b.transform || b.clock!=clock)
                throw new Exception("Unreachable "+b.name+" hit "+press.transform);
        }
        var cam=Camera.main;
        var rt=new RenderTexture(1400,900,24){antiAliasing=4};
        cam.targetTexture=rt;
        var temp=new Material(clock.seasonalMeshes[0].sharedMaterial);
        if(!temp.GetTexture("_Shade") && File.Exists(Dir+"Sunlight.png"))
            throw new Exception("Missing baked sunlight");
        foreach(var r in clock.seasonalMeshes)r.sharedMaterial=temp;
        void Shot(string name,V eye,V look,float fov)
        {
            cam.transform.position=eye;
            cam.transform.LookAt(look);
            cam.fieldOfView=fov;
            cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes("Logs/"+name+".png",tex.EncodeToPNG());
            RenderTexture.active=null;
            Object.DestroyImmediate(tex);
        }
        Shot("Arrival",new V(0,1.56f,-3),new V(0,1.82f,3),72);
        Shot("Dial",new V(.18f,1.44f,-1.72f),new V(-.13f,1.06f,-.93f),46);
        for(int i=0;i<4;i++){
            var w=Vector4.zero; w[i]=1; temp.SetVector("_Seasons",w);
            Shot(Marks[i],new V(-4.88f,1.82f,-3.55f),new V(.7f,2.08f,3.92f),58);
        }
        cam.targetTexture=null;
        rt.Release();
        Debug.Log("SEASON PREVIEW PASS");
    }
}
