using UdonSharp;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class SeasonControl : UdonSharpBehaviour
{
    public SeasonClock clock;
    public int index;

    public override void Interact()
    {
        clock.Choose(index);
    }
}
