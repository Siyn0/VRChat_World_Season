using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class GalleryMirrorSwitch : UdonSharpBehaviour
{
    public GameObject mirror;

    public override void Interact()
    {
        bool show = !mirror.activeSelf;
        mirror.SetActive(show);
        GetComponent<Renderer>().material.SetFloat("_Lit", show ? 1f : 0f);
    }
}
