using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDKBase;
using VRC.SDK3.ClientSim;
using VRC.Udon;

// Batch-mode smoke test. Exercise compiled Udon rather than calling its C# proxy.
[InitializeOnLoad]
public static class SeasonPlayTest
{
    const string Key="Season.PlayCheck";
    static int step;
    static float until;
    static UdonBehaviour clock;
    static UdonBehaviour[] buttons=new UdonBehaviour[6];
    static Renderer orchard;
    static Material pool;
    static AudioSource music;
    static Transform hand;
    static Transform[] gears;
    static Quaternion rest;
    static float heldAngle;
    static SeasonPlayTest(){ EditorApplication.update+=Check; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Season/Scenes/Season.unity");
        SessionState.SetFloat(Key,(float)EditorApplication.timeSinceStartup+220);
        EditorApplication.EnterPlaymode();
    }
    static void Expect(bool ok,string message)
    {
        if(!ok)throw new Exception(message+" at "+step);
        Debug.Log("SEASON SIM "+message);
    }
    static void Verify(int season)
    {
        Vector4 expected=Vector4.zero;
        expected[season]=1;
        Vector4 actual=orchard.sharedMaterial.GetVector("_Seasons");
        Expect(Vector4.Distance(actual,expected)<.005f,"season "+season+" got "+actual);
    }
    static float DialAngle()
    {
        return (Quaternion.Inverse(rest)*hand.localRotation).eulerAngles.y;
    }
    static void VerifyDial(float degrees,float tolerance=.15f)
    {
        Expect(Mathf.Abs(Mathf.DeltaAngle(degrees,DialAngle()))<tolerance,
            "dial "+DialAngle()+" expected "+degrees);
        for(int i=0;i<2;i++){
            float ratio=i==0?3f:-7f/3f;
            var expected=rest*Quaternion.Euler(0,degrees*ratio,0);
            Expect(Quaternion.Angle(expected,gears[i].localRotation)<3*tolerance,"gear "+i+" aligned");
        }
    }
    static void VerifyPause(bool paused)
    {
        Expect((bool)clock.GetProgramVariable("paused")==paused,"paused "+paused);
        Expect(buttons[4].InteractionText==(paused?"当前：暂停":"当前：流动"),"crown text "+buttons[4].InteractionText);
    }
    static void VerifyCalendar()
    {
        // Replay a pause from another player between two solar terms.
        clock.SetProgramVariable("secondsPerSeason",180);
        clock.SetProgramVariable("positionMs",45000);
        clock.SetProgramVariable("paused",true);
        clock.OnDeserialization(default);
        VerifyPause(true);
        VerifyDial(22.5f);
        clock.SetProgramVariable("positionMs",0);
        clock.SetProgramVariable("epoch",Networking.GetServerTimeInMilliseconds());
        clock.SetProgramVariable("paused",false);
        clock.OnDeserialization(default);
        VerifyPause(false);

        // Sample both the labelled ticks and halfway points using the compiled Update.
        for(int i=0;i<=48;i++){
            clock.SetProgramVariable("epoch",Networking.GetServerTimeInMilliseconds()-i*15000);
            clock.RunProgram("_update");
            if(Mathf.Abs(Mathf.DeltaAngle(i*7.5f,DialAngle()))>.1f)
                throw new Exception("Solar dial error after "+i*15+"s at "+DialAngle());
        }
        Expect((int)clock.GetProgramVariable("current")==0,"24 solar terms and return to spring");
    }
    static void PhotographMirror(Camera camera)
    {
        var target=RenderTexture.GetTemporary(1600,960,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var photo=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        var oldTarget=camera.targetTexture;
        var position=camera.transform.position;
        var rotation=camera.transform.rotation;
        try
        {
            camera.targetTexture=target;
            camera.transform.position=new Vector3(.91f,1.61f,-2.63f);
            camera.transform.LookAt(new Vector3(.39f,1.53f,2.6f));
            camera.Render();
            RenderTexture.active=target;
            photo.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            photo.Apply();
            System.IO.File.WriteAllBytes("Logs/MirrorClientSim.png",photo.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            camera.targetTexture=oldTarget;
            camera.transform.SetPositionAndRotation(position,rotation);
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(photo);
        }
    }
    static void VerifyGuidance(Camera camera,Texture2D frame,Action sample)
    {
        var grace=GameObject.Find("Season Courtyard/Grace").GetComponent<MeshRenderer>();
        var original=grace.sharedMaterial;
        var test=new Material(original);
        try
        {
            grace.sharedMaterial=test;
            camera.fieldOfView=74;
            foreach(float distance in new[]{8.5f,.6f}){
                camera.transform.position=grace.transform.position+new Vector3(0,1.4f,distance);
                // Look along each ribbon and isolate its contribution in the same frame.
                foreach(string ribbon in new[]{"_Guidance","_LowGuidance"}){
                    var bend=ribbon=="_Guidance"?new Vector3(.81f,1.16f,-1.08f):new Vector3(-1.12f,.88f,.13f);
                    camera.transform.LookAt(grace.transform.position+bend);
                    sample();
                    var lit=frame.GetPixels32();
                    test.SetFloat(ribbon,0);
                    sample();
                    var unlit=frame.GetPixels32();
                    test.SetFloat(ribbon,original.GetFloat(ribbon));
                    int count=0;
                    for(int i=0;i<lit.Length;i++)
                        if(lit[i].r>unlit[i].r+24)count++;
                    Expect(count>30,ribbon+" at "+distance+"m, lit pixels "+count);
                }
            }
        }
        finally
        {
            grace.sharedMaterial=original;
            UnityEngine.Object.Destroy(test);
        }
    }
    static void VerifyViews()
    {
        var button=GameObject.Find("Looking Glass").GetComponent<UdonBehaviour>();
        var plane=(GameObject)button.GetProgramVariable("mirror");
        var dial=button.GetComponent<Renderer>();
        Expect(plane.activeSelf && dial.sharedMaterial.GetFloat("_Lit")==1,"mirror on");

        // Put a distinct test colour BEHIND the camera on the local avatar layer.
        // It can only reach the middle pixel through the SDK reflection.
        var camera=new GameObject("Test spectator").AddComponent<Camera>();
        camera.enabled=false;
        camera.transform.position=new Vector3(-1.36f,1.6f,-2.25f);
        camera.cullingMask=LayerMask.GetMask("Default","Water","Environment","Player","Interactive");
        var rt=new RenderTexture(640,384,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false,true);
        camera.targetTexture=rt;
        var marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.layer=LayerMask.NameToLayer("MirrorReflection");
        marker.transform.position=camera.transform.position-Vector3.forward;
        marker.transform.localScale=Vector3.one*.58f;
        var pink=new Material(Shader.Find("Unlit/Color")){color=Color.magenta};
        marker.GetComponent<Renderer>().sharedMaterial=pink;
        var previous=RenderTexture.active;
        void Sample()
        {
            camera.Render();
            RenderTexture.active=rt;
            frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            frame.Apply();
            RenderTexture.active=previous;
        }
        try
        {
            Sample();
            var result=frame.GetPixel(320,192);
            var background=frame.GetPixel(220,209);
            float opacity=plane.GetComponent<Renderer>().sharedMaterial.GetFloat("_Opacity");
            marker.layer=LayerMask.NameToLayer("Player");
            Sample();
            var remote=frame.GetPixel(320,192);
            marker.SetActive(false);
            PhotographMirror(camera);
            button.Interact();
            Expect(!plane.activeSelf && dial.sharedMaterial.GetFloat("_Lit")==0,"mirror off");
            Sample();
            Color center=frame.GetPixel(320,192);
            Color garden=frame.GetPixel(220,209);
            Debug.Log("SEASON REFLECTION center "+center+" -> "+result+" garden "+garden+" -> "+background);
            var expected=Color.Lerp(center,Color.magenta,opacity);
            Expect(opacity>.5f && opacity<1 && ((Vector4)(result-expected)).magnitude<.05f,
                "translucent local reflection");
            Expect(((Vector4)(remote-expected)).magnitude<.05f,"translucent remote layer");
            Expect(((Vector4)(background-garden)).magnitude<.025f,"unchanged courtyard through mirror");
            Expect(!music.mute && !(bool)clock.GetProgramVariable("paused"),"local mirror independent of music and clock");
            VerifyGuidance(camera,frame,Sample);
        }
        finally
        {
            camera.targetTexture=null;
            rt.Release();
            UnityEngine.Object.Destroy(camera.gameObject);
            UnityEngine.Object.Destroy(marker);
            UnityEngine.Object.Destroy(pink);
            UnityEngine.Object.Destroy(frame);
            UnityEngine.Object.Destroy(rt);
        }
    }
    static void Check()
    {
        float deadline=SessionState.GetFloat(Key,0);
        if(deadline==0)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout at "+step);
            if(!EditorApplication.isPlaying || !ClientSimMain.HasInstance() || Time.time<3 || Time.time<until)return;
            var player=Networking.LocalPlayer;
            if(!Utilities.IsValid(player))return;
            var spawn=new Vector3(0,0,-3);
            if(step==0 && clock==null){
                Expect(Vector3.Distance(spawn,player.GetPosition())<.35f,"spawn "+player.GetPosition());
                clock=GameObject.Find("Season Clock").GetComponent<UdonBehaviour>();
                for(int i=0;i<6;i++)buttons[i]=GameObject.Find("Switch "+i).GetComponent<UdonBehaviour>();
                orchard=GameObject.Find("Orchard").GetComponent<Renderer>();
                pool=GameObject.Find("Tarn").GetComponent<Renderer>().sharedMaterial;
                music=(AudioSource)clock.GetProgramVariable("music");
                Expect(music && music.clip && music.playOnAwake && music.loop && music.isPlaying,
                    "background music autoplay and loop");
                Debug.Log("SEASON BGM "+music.clip.name+" "+music.clip.length+"s channels="+music.clip.channels);
                hand=GameObject.Find("Hand").transform;
                gears=(Transform[])clock.GetProgramVariable("gears");
                rest=(Quaternion)clock.GetProgramVariable("tilt");
                Verify(0);
                VerifyPause(false);
                int elapsed=Networking.GetServerTimeInMilliseconds()-(int)clock.GetProgramVariable("epoch");
                VerifyDial(elapsed/2000f);
                heldAngle=DialAngle();
                var button=GameObject.Find("Looking Glass").GetComponent<UdonBehaviour>();
                Expect(!((GameObject)button.GetProgramVariable("mirror")).activeSelf,"mirror initially off");
                // Batch mode can leave ClientSim's MenuCanvas in front of the spawn.
                // Test the world, including its triggers, without the SDK's internal UI.
                int worldMask=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("InternalUI");
                var eye=player.GetPosition()+Vector3.up*1.58f;
                var aim=button.GetComponent<Collider>().bounds.center-eye;
                bool found=Physics.Raycast(eye,aim,out var hit,button.proximity,worldMask);
                Expect(found && hit.transform==button.transform,
                    "reachable from spawn, first hit "+(found?hit.transform.name:"none"));
                button.Interact();
                // Wait for the SDK mirror camera to initialize before checking the pixels.
                until=Time.time+.6f;
                return;
            }
            if(step==0){
                Expect(DialAngle()>heldAngle+.1f,"sweep between marks");
                VerifyViews();
                buttons[5].Interact();
                Expect(music.mute,"local music off");
                buttons[5].Interact();
                Expect(!music.mute,"local music on");
                // Cross the end of the stream during the first seasonal transition.
                music.time=music.clip.length-1.5f;
                buttons[4].Interact();
                VerifyPause(true);
                clock.SetProgramVariable("secondsPerSeason",5);
                buttons[1].Interact();
                until=Time.time+5.9f;
            }else if(step<=4){
                if(step==1)Expect(music.isPlaying && music.time<music.clip.length*.5f,
                    "music looped to "+music.time+"s");
                Verify(step%4);
                if(step<=3)VerifyDial(step*90f);
                if(step==4){
                    // Cross winter -> spring automatically, including the -7/3 gear.
                    int elapsed=Networking.GetServerTimeInMilliseconds()-(int)clock.GetProgramVariable("epoch");
                    float expected=270f+elapsed*.018f;
                    VerifyDial(expected,1.5f);
                    Expect(DialAngle()>60 && DialAngle()<90,"mid-spring before pause");
                    buttons[4].Interact();
                    VerifyPause(true);
                    heldAngle=DialAngle();
                    until=Time.time+1.2f;
                }else if(step==3){
                    buttons[4].Interact();
                    VerifyPause(false);
                    until=Time.time+9.2f;
                }else{
                    buttons[(step+1)%4].Interact();
                    until=Time.time+4;
                }
            }else if(step==5){
                VerifyDial(360+heldAngle);
                buttons[4].Interact();
                VerifyPause(false);
                VerifyDial(360+heldAngle);
                until=Time.time+5f;
            }else if(step==6){
                Verify(1);
                int elapsed=Networking.GetServerTimeInMilliseconds()-(int)clock.GetProgramVariable("epoch");
                VerifyDial(360+heldAngle+elapsed*.018f,1.5f);
                player.TeleportTo(new Vector3(0,.2f,-8),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==7){
                Expect(Vector3.Distance(new Vector3(0,0,-8),player.GetPosition())<.23f,"hall floor");
                player.TeleportTo(new Vector3(.7f,.37f,7),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==8){
                Expect(Vector3.Distance(new Vector3(.7f,0,7),player.GetPosition())<.23f,"causeway");
                Expect(pool.GetVector("_Ripple0").w==0,"dry causeway");
                player.TeleportTo(new Vector3(-5.7f,.34f,8),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==9){
                Expect(Vector3.Distance(new Vector3(-5.7f,-.33f,8),player.GetPosition())<.075f,"wading "+player.GetPosition());
                var first=pool.GetVector("_Ripple0");
                Expect(Mathf.Abs(first.x+5.7f)<.1f && Mathf.Abs(first.y-8)<.1f && first.w==1,"entry ripple "+first);
                player.TeleportTo(new Vector3(-5.08f,-.3f,8),Quaternion.identity);
                until=Time.time+1;
            }else if(step==10){
                bool wake=false;
                for(int i=1;i<12;i++){
                    Vector4 ring=pool.GetVector("_Ripple"+i);
                    if(Mathf.Abs(ring.x+5.08f)<.1f && Mathf.Abs(ring.w-.76f)<.01f)wake=true;
                }
                Expect(wake,"moving wake");
                until=Time.time+2;
            }else if(step==11){
                bool idle=false;
                for(int i=1;i<12;i++){
                    if(Mathf.Abs(pool.GetVector("_Ripple"+i).w-.23f)<.01f)idle=true;
                }
                Expect(idle,"gentle idle ripple");
                player.TeleportTo(new Vector3(12,-6,0),Quaternion.identity);
                until=Time.time+3;
            }else{
                for(int i=0;i<12;i++){
                    var hit=pool.GetVector("_Ripple"+i);
                    if(hit.w>0 && pool.GetFloat("_RippleTime")-hit.z<2.399f)throw new Exception("Ripple after leaving pool");
                }
                Expect(Vector3.Distance(spawn,player.GetPosition())<.35f,"respawn");
                VerifyCalendar();
                Debug.Log("SEASON SIM PASS");
                SessionState.EraseFloat(Key);
                EditorApplication.Exit(0);
            }
            step++;
        }
        catch(Exception e)
        {
            Debug.LogError("SEASON SIM FAIL "+e);
            SessionState.EraseFloat(Key);
            EditorApplication.Exit(1);
        }
    }
}
