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
    static AudioSource music;
    static Transform hand;
    static Quaternion rest;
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
        Expect(Quaternion.Angle(rest*Quaternion.Euler(0,90*season,0),hand.localRotation)<.2f,"dial alignment");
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
            if(step==0){
                Expect(Vector3.Distance(spawn,player.GetPosition())<.35f,"spawn "+player.GetPosition());
                clock=GameObject.Find("Season Clock").GetComponent<UdonBehaviour>();
                for(int i=0;i<6;i++)buttons[i]=GameObject.Find("Switch "+i).GetComponent<UdonBehaviour>();
                orchard=GameObject.Find("Orchard").GetComponent<Renderer>();
                music=GameObject.Find("FourSeasons").GetComponent<AudioSource>();
                hand=GameObject.Find("Hand").transform;
                rest=hand.localRotation;
                Verify(0);
                buttons[5].Interact();
                Expect(music.mute,"local music off");
                buttons[5].Interact();
                Expect(!music.mute,"local music on");
                buttons[4].Interact();
                Expect((bool)clock.GetProgramVariable("paused"),"pause");
                clock.SetProgramVariable("secondsPerSeason",5);
                buttons[1].Interact();
                until=Time.time+5.9f;
            }else if(step<=4){
                Verify(step%4);
                if(step==4){
                    buttons[4].Interact();
                    Expect(!(bool)clock.GetProgramVariable("paused"),"resume");
                    until=Time.time+9.2f;
                }else{
                    buttons[(step+1)%4].Interact();
                    until=Time.time+4;
                }
            }else if(step==5){
                Verify(1);
                player.TeleportTo(new Vector3(0,.2f,-8),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==6){
                Expect(Vector3.Distance(new Vector3(0,0,-8),player.GetPosition())<.23f,"hall floor");
                player.TeleportTo(new Vector3(.7f,.37f,7),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==7){
                Expect(Vector3.Distance(new Vector3(.7f,0,7),player.GetPosition())<.23f,"causeway");
                player.TeleportTo(new Vector3(-5.7f,.34f,8),Quaternion.identity);
                until=Time.time+1.6f;
            }else if(step==8){
                Expect(Vector3.Distance(new Vector3(-5.7f,-.33f,8),player.GetPosition())<.23f,"wading");
                player.TeleportTo(new Vector3(12,-6,0),Quaternion.identity);
                until=Time.time+2;
            }else{
                Expect(Vector3.Distance(spawn,player.GetPosition())<.35f,"respawn");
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
