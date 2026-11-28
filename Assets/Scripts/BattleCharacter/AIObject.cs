public class AIObject : RoleObject
{
    protected override void Awake()
    {
        base.Awake();
        InputSource = new AIInputSource();
    }
}