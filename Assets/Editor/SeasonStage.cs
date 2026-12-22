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

// Courtyard integration and offline camera checks.
public static class SeasonStage
{
    const string ScenePath = "Assets/Season/Scenes/Season.unity";
    const string Dir = "Assets/Season/Garden/";
    static readonly string[] Marks = {"Spring","Summer","Autumn","Winter"};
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
        Solid("Walkable terrace",new V(0,-.15f,-7.3f),new V(22,.3f,17.16f));
        Solid("Instrument table",new V(0,.413f,-.93f),new V(1.37f,.826f,.75f));
        Solid("Gallery floor",new V(0,-.58f,12),new V(22,.5f,22.2f));
        Solid("Causeway",new V(0,-.042f,12),new V(3.87f,.14f,22.2f));
        Solid("Rear wall",new V(0,5,-15.36f),new V(22,10,.83f));
        Solid("Distant ruins",new V(0,4,22.6f),new V(22,10,.35f));
        Solid("Vault",new V(0,10.72f,-7.32f),new V(22,1.6f,16.82f));
        foreach(int s in new[]{-1,1})
        {
            Solid("Gallery wall",new V(s*11.17f,5,-7),new V(.93f,10,16.6f));
            Solid("Ridge",new V(s*10.97f,4,12),new V(.36f,10,22.3f));
            for(int j=0;j<4;j++)
            {
                foreach(float x in new[]{4.5f,10.74f})
                    Solid("Vault pier",new V(x*s,2.78f,.65f-5.15f*j),new V(1.25f,5.56f,1.25f));
                Solid("Candelabrum",new V(s*3.38f,.79f,.18f-j*5.15f),new V(.58f,1.58f,.58f));
            }
            for(int j=0;j<3;j++)
            {
                Solid("Sofa",new V(8.86f*s,.282f,-1.925f-5.15f*j),new V(.88f,.564f,3.54f));
                Solid("Sofa back",new V(9.21f*s,.94f,-1.925f-5.15f*j),new V(.21f,.82f,3.54f));
            }
        }
        foreach(V p in new[]{new V(-3.09f,1.52f,15.38f),new V(5.58f,1.52f,17.31f),new V(10.41f,1.52f,5.6f),new V(-10.58f,1.52f,8.01f)})
            Solid("Ash",p,new V(1.02f,3.3f,1.02f));
        // Use the bank and individual rocks as walkable geometry above the shallow pool floor.
        garden.Find("Terrace").gameObject.AddComponent<MeshCollider>().sharedMesh=garden.Find("Terrace").GetComponent<MeshFilter>().sharedMesh;
    }
    static void Bind(Material mat,string slot,string name)
    {
        foreach(string suffix in new[]{"diff","nor_gl"}){
            string path=Dir+"Surfaces/"+name+"_"+suffix+"_2k.jpg";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            bool srgb=suffix=="diff";
            if(imp.sRGBTexture!=srgb || imp.anisoLevel!=8){
                imp.sRGBTexture=srgb;
                imp.anisoLevel=8;
                imp.textureCompression=TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            var image=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!image)throw new Exception("Missing "+path);
            mat.SetTexture(slot+(srgb?"":"N"),image);
        }
    }
    // One-time migration, keeping the authored Udon, audio and instrument references.
    public static void Upgrade()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        garden=GameObject.Find("Season Courtyard").transform;
        if(garden.Find("Reliquary")||!garden.Find("Tree bed"))throw new Exception("Expected the original terrace");
        var clock=Object.FindObjectOfType<SeasonClock>();
        var paint=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Season.mat");
        Bind(paint,"_Stone","concrete_floor_02");
        Bind(paint,"_Brick","rock_wall_02");
        Bind(paint,"_Soil","forest_ground_04");
        Bind(paint,"_Cliff","rock_face_03");
        Bind(paint,"_Wood","bark_willow_02");
        EditorUtility.SetDirty(paint);
        var pool=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Tarn.mat");
        if(!pool){
            pool=new Material(Shader.Find("Season/Tarn"));
            AssetDatabase.CreateAsset(pool,Dir+"Tarn.mat");
        }
        pool.renderQueue=2980;
        EditorUtility.SetDirty(pool);
        var list=clock.seasonalMeshes.ToList();
        foreach(string part in new[]{"Understory","Reliquary","Tarn"}){
            var go=Node(part,garden,V.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+part+".grove");
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=part=="Tarn"?pool:paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            list.Add(renderer);
        }
        clock.seasonalMeshes=list.ToArray();
        EditorUtility.SetDirty(clock);
        UdonSharpEditorUtility.CopyProxyToUdon(clock);
        EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(clock));
        string[] obsolete={"Walkable terrace","Instrument table","Main tree","Tree bed","Garden rail","Lotus pond","Bench","Bench back","Pillar","Stone lamp","Tree trunk"};
        for(int i=garden.childCount-1;i>=0;i--){
            var t=garden.GetChild(i);
            if(t.GetComponent<Collider>() && obsolete.Contains(t.name))Object.DestroyImmediate(t.gameObject);
        }
        Boundaries();
        var sun=Object.FindObjectOfType<Light>();
        sun.transform.rotation=Quaternion.Euler(54,226,0);
        sun.intensity=.83f;
        RenderSettings.ambientLight=new Color(.56f,.574f,.63f);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
        CourtyardLighting.Bake();
    }
    public static void Rebuild()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var floor=GameObject.Find("Gallery floor");
        if(!floor)throw new Exception("Expected the open gallery");
        floor.transform.localPosition=new V(0,-.58f,12);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
        CourtyardLighting.Bake();
    }
    static void Frame(Camera cam,Texture2D image,string name)
    {
        var previous=RenderTexture.active;
        try {
            cam.Render();
            RenderTexture.active=cam.targetTexture;
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
            if(name!=null)File.WriteAllBytes("Logs/"+name+".png",image.EncodeToPNG());
        }
        finally { RenderTexture.active=previous; }
    }

    // Only the temporary material uses a fixed clock for the companion's idle poses.
    public static void Companion() => CaptureCompanion(false);
    public static void CompanionMotion() => CaptureCompanion(true);
    static void CaptureCompanion(bool motion)
    {
        EditorSceneManager.OpenScene(ScenePath);
        var pet=GameObject.Find("Season Courtyard/GPT");
        var mesh=pet.GetComponent<MeshFilter>().sharedMesh;
        var renderer=pet.GetComponent<MeshRenderer>();
        var original=renderer.sharedMaterial;
        if(!mesh || !renderer.enabled || pet.GetComponent<Collider>() ||
           original.shader.name!="Season/GPT" || !original.shader.isSupported ||
           original.GetFloat("_PreviewTime")>=0 || !mesh.HasVertexAttribute(VertexAttribute.TexCoord1))
            throw new Exception("Missing companion mesh, face or idle animation");
        Physics.SyncTransforms();
        if(!Physics.Raycast(pet.transform.position+V.up*.05f,V.down,out var seat,.08f) ||
           seat.collider.name!="Sofa" || Mathf.Abs(seat.distance-.0625f)>.003f)
            throw new Exception("GPT must sit on a cushion");
        var cam=Camera.main;
        var sample=new Material(original);
        var rt=RenderTexture.GetTemporary(1280,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var pos=cam.transform.position;
        var rot=cam.transform.rotation;
        float fov=cam.fieldOfView;
        var target=cam.targetTexture;
        void Shot(string name,V eye,V look,float angle,float time)
        {
            cam.transform.position=pet.transform.TransformPoint(eye);
            cam.transform.LookAt(pet.transform.TransformPoint(look));
            cam.fieldOfView=angle;
            sample.SetFloat("_PreviewTime",time);
            Frame(cam,image,name);
        }
        // Pan off the shoulder. The centre of this view is empty of GPT, even
        // when waving. Compare against the same frame without the companion.
        void CheckPan()
        {
            Color[] CentrePixels() => image.GetPixels(image.width/2-128,image.height/2-128,256,256);
            var visible=CentrePixels();
            renderer.enabled=false;
            try { Frame(cam,image,null); }
            finally { renderer.enabled=true; }
            var hidden=CentrePixels();
            int changed=0;
            for(int i=0;i<visible.Length;i++)
                if(((Vector4)(visible[i]-hidden[i])).sqrMagnitude>.01f)changed++;
            Debug.Log($"SEASON GPT off-axis centre changed pixels: {changed}");
            if(changed>8)throw new Exception("GPT geometry reached the crosshair after panning away");
        }
        try {
            renderer.sharedMaterial=sample;
            cam.targetTexture=rt;
            V centre=new V(.032f,.168f,-.13f);
            V face=new V(0,.40f,-.08f);
            Shot("GPT",new V(-.16f,.58f,-1.84f),centre,39,1.5f);
            Shot("GPTFace",new V(-.048f,.525f,-.95f),face,42,.2f);
            Shot("GPTFront",new V(.03f,.345f,-3.72f),centre,18,0);
            Shot("GPTHigh",new V(-.76f,1.06f,-1.61f),centre,46,2.7f);
            Shot("GPTSide",new V(1.35f,.46f,-1.01f),centre,48,3.5f);
            V profileEye=new V(.81f,.365f,-.151f);
            Shot("GPTProfile",profileEye,new V(0,.328f,-.095f),42,.2f);
            Shot("GPTPan",profileEye,new V(0,.425f,-.55f),58,.2f);
            CheckPan();
            Shot("GPTPanLeft",new V(-.81f,.365f,-.151f),new V(0,.425f,-.55f),58,1.5f);
            CheckPan();
            Shot("GPTNear",new V(-1.11f,1.05f,-2.23f),centre,30,1.7f);
            Shot("GPTSeat",new V(-1.4f,1,-3.28f),new V(-.56f,.25f,0),41,5);
            if(motion){
                Directory.CreateDirectory("Logs/GPTMotion");
                for(int frame=0;frame<240;frame++){
                    float t=frame/30f;
                    float walk=Mathf.SmoothStep(0,1,t/3.8f);
                    float close=Mathf.SmoothStep(0,1,(t-3.8f)/3.5f);
                    V eye=V.Lerp(new V(-1.57f,1,-3.66f),new V(-.27f,.61f,-1.83f),walk);
                    eye=V.Lerp(eye,new V(.08f,.56f,-.95f),close);
                    Shot("GPTMotion/"+frame.ToString("D4"),eye,
                        V.Lerp(centre,face,close),42,t);
                }
            }
            if(ShaderUtil.ShaderHasError(original.shader))throw new Exception("GPT shader error");
            Debug.Log("SEASON GPT cushion, material and idle poses PASS");
        }
        finally {
            renderer.sharedMaterial=original;
            cam.targetTexture=target;
            cam.transform.SetPositionAndRotation(pos,rot);
            cam.fieldOfView=fov;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(sample);
        }
    }

    // Sample the same current from the entrance, at knee height and looking down.
    // Only the temporary copy uses a fixed clock. The world always uses shader time.
    public static void GraceMotion()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam=Camera.main;
        var grace=GameObject.Find("Season Courtyard/Grace").GetComponent<MeshRenderer>();
        var original=grace.sharedMaterial;
        var sample=new Material(original);
        var rt=RenderTexture.GetTemporary(1440,864,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        Directory.CreateDirectory("Logs/GraceMotion");
        int frame=0;
        void Take(int count,V eye,V aim,float fov)
        {
            cam.transform.position=eye;
            cam.transform.LookAt(aim);
            cam.fieldOfView=fov;
            for(int i=0;i<count;i++,frame++){
                sample.SetFloat("_PreviewTime",frame/30f);
                Frame(cam,image,"GraceMotion/"+frame.ToString("D4"));
            }
        }
        try {
            cam.targetTexture=rt;
            grace.sharedMaterial=sample;
            Take(165,new V(-.47f,1.49f,-2.3f),new V(0,1.12f,-7.1f),42);
            Take(90,new V(.14f,.52f,-5.01f),new V(0,.48f,-7.1f),38);
            Take(105,new V(-.75f,1.41f,-4.35f),new V(0,.78f,-7.1f),51);
            Debug.Log("SEASON Grace motion frames "+frame);
        }
        finally {
            grace.sharedMaterial=original;
            cam.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(sample);
        }
    }
    public static void Preview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var descriptor=Object.FindObjectOfType<VRCSceneDescriptor>();
        Physics.SyncTransforms();
        if(!Physics.Raycast(descriptor.spawns[0].position,V.down,out var hit,.25f) || hit.collider.name!="Walkable terrace")
            throw new Exception("Unsafe spawn");
        foreach(float x in new[]{-1.1f,1.1f})
            for(float d=-14;d<22;d+=.33f){
                if(!Physics.Raycast(new V(x,.7f,d),V.down,out var stone,1f) || Mathf.Abs(stone.point.y)>.19f)
                    throw new Exception("Unsafe gallery path "+x+" "+d);
                if(Physics.CheckSphere(new V(x,1.32f,d),.24f))
                    throw new Exception("Blocked gallery path "+x+" "+d);
            }
        Debug.Log("SEASON two walk lanes clear");
        var clock=Object.FindObjectOfType<SeasonClock>();
        if(!clock || !clock.paper || !clock.music.clip || clock.gears.Any(g=>!g) || clock.seasonalMeshes.Length!=9)
            throw new Exception("Clock references");
        var controls=Object.FindObjectsOfType<SeasonControl>();
        if(controls.Length!=6)throw new Exception("Control count");
        foreach(var b in controls)
        {
            V eye=new V(b.index==5?-.24f:0,1.58f,-1.83f);
            if(!Physics.Raycast(eye,b.transform.position-eye,out var press,2.2f) || press.transform!=b.transform || b.clock!=clock)
                throw new Exception("Unreachable "+b.name+" hit "+press.transform);
        }
        var button=Object.FindObjectOfType<GalleryMirrorSwitch>();
        if(!button || !button.mirror || button.mirror.activeSelf || button.mirror.GetComponent<Collider>())
            throw new Exception("Missing or obstructing mirror");
        var mirror=button.mirror.GetComponent<VRCMirrorReflection>();
        if(!mirror || mirror.m_ReflectLayers.value!=LayerMask.GetMask("Player","MirrorReflection")
           || mirror.cameraClearFlags!=MirrorClearFlags.SolidColor || mirror.customClearColor.a!=0)
            throw new Exception("Unexpected mirror mask or background");
        V switchEye=new V(.13f,1.58f,-1.83f);
        V handle=button.GetComponent<Collider>().bounds.center;
        if(!Physics.Raycast(switchEye,handle-switchEye,out var mirrorHit,2.2f)
            || mirrorHit.transform!=button.transform)throw new Exception("Unreachable mirror switch");
        Debug.Log("SEASON mirror switch reachable, plane clear");
        var cam=Camera.main;
        var rt=new RenderTexture(1600,960,24){antiAliasing=4};
        cam.targetTexture=rt;
        var temp=new Material(clock.seasonalMeshes[0].sharedMaterial);
        if(!temp.GetTexture("_Shade") && File.Exists(Dir+"Sunlight.png"))
            throw new Exception("Missing baked sunlight");
        var lake=new Material(GameObject.Find("Tarn").GetComponent<Renderer>().sharedMaterial);
        if(lake.renderQueue!=2980 || !lake.HasProperty("_Ripple11"))throw new Exception("Water material");
        long triangles=0;
        foreach(var r in clock.seasonalMeshes){
            r.sharedMaterial=r.name=="Tarn"?lake:temp;
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            if(!mesh)throw new Exception("Missing "+r.name);
            triangles+=mesh.GetIndexCount(0)/3;
        }
        foreach(var property in temp.GetTexturePropertyNames())
            if(!temp.GetTexture(property))throw new Exception("Missing "+property);
        Debug.Log("SEASON geometry "+triangles);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        void Shot(string name,V eye,V look,float fov)
        {
            cam.transform.position=eye;
            cam.transform.LookAt(look);
            cam.fieldOfView=fov;
            Frame(cam,image,name);
        }
        Shot("Arrival",new V(0,1.56f,-3),new V(0,2.38f,3),68);
        Shot("Hall",new V(-2.42f,1.63f,-1.18f),new V(.36f,4.41f,-10),80);
        var grace=GameObject.Find("Season Courtyard/Grace").GetComponent<MeshRenderer>();
        if(!grace.enabled || !grace.GetComponent<MeshFilter>().sharedMesh || grace.GetComponent<Collider>()
            || V.Distance(grace.transform.position,new V(0,.005f,-7.1f))>.001f
            || grace.sharedMaterial.shader.name!="Season/Grace" || !grace.sharedMaterial.shader.isSupported
            || grace.sharedMaterial.GetFloat("_PreviewTime")>=0)
            throw new Exception("Sun inlay effect");
        Shot("Guidance",new V(-1.4f,1.54f,1.34f),new V(0,1.15f,-7.1f),43);
        Shot("Grace",new V(-.75f,1.41f,-4.35f),new V(0,.78f,-7.1f),51);
        Shot("GraceLow",new V(.12f,.46f,-5.23f),new V(0,.44f,-7.1f),36);
        Shot("GraceAbove",new V(.08f,1.56f,-6.29f),new V(0,.18f,-7.1f),56);
        if(ShaderUtil.ShaderHasError(grace.sharedMaterial.shader))throw new Exception("Grace shader error");
        Debug.Log("SEASON grace on sun inlay, animated, no collider");
        Shot("Portico",new V(1.4f,1.7f,-12.85f),new V(0,3.64f,.18f),72);
        Shot("Facade",new V(.15f,1.5f,13.52f),new V(0,6.05f,0),77);
        Shot("Dial",new V(.18f,1.44f,-1.72f),new V(-.13f,1.06f,-.93f),46);
        Shot("LookingGlass",new V(.31f,1.33f,-1.64f),new V(.236f,1.024f,-.96f),40);
        // Compare both states from the same seat without changing the saved material.
        var stand=button.GetComponent<Renderer>();
        var original=stand.sharedMaterial;
        if(!original.GetTexture("_Hall"))throw new Exception("Missing table mirror reflection");
        var sample=new Material(original);
        stand.sharedMaterial=sample;
        V deskEye=new V(0,1.43f,-2.42f),deskAim=new V(0,1.165f,-.94f);
        Shot("Desk",deskEye,deskAim,47);
        sample.SetFloat("_Lit",1);
        Shot("DeskOn",deskEye,deskAim,47);
        stand.sharedMaterial=original;
        Object.DestroyImmediate(sample);
        if(ShaderUtil.ShaderHasError(original.shader))throw new Exception("Looking glass shader error");
        for(int i=0;i<4;i++){
            var w=Vector4.zero; w[i]=1; temp.SetVector("_Seasons",w);
            lake.SetVector("_Seasons",w);
            clock.hand.localRotation=Quaternion.Euler(-25,0,0)*Quaternion.Euler(0,90*i,0);
            Shot(Marks[i],new V(-6.65f,1.6f,2.42f),new V(1.26f,3.11f,16.71f),64);
            Shot(Marks[i]+"Walk",new V(.62f,1.49f,2.23f),new V(.5f,3.52f,16.8f),69);
            if(i==0){
                lake.SetVector("_Ripple0",new Vector4(-5.82f,7.05f,0,1));
                lake.SetVector("_Ripple1",new Vector4(-5.38f,7.4f,.41f,.76f));
                lake.SetFloat("_RippleTime",.9f);
                Shot("Ripples",new V(-5.92f,1.3f,5.38f),new V(-5.58f,-.17f,7.64f),66);
                lake.SetFloat("_RippleTime",4f);
            }
            if(i==2)Shot("AutumnHall",new V(0,1.68f,-6.12f),new V(0,3.51f,6),69);
            if(i==1)Shot("Starlight",new V(4.32f,1.28f,4.7f),new V(-3.38f,5.21f,15.74f),77);
        }
        cam.targetTexture=null;
        Object.DestroyImmediate(image);
        rt.Release();
        if(ShaderUtil.ShaderHasError(temp.shader)||ShaderUtil.ShaderHasError(lake.shader))throw new Exception("Shader error");
        Debug.Log("SEASON PREVIEW PASS");
    }
}
