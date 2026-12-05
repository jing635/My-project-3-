public class PlayerObject : RoleObject
{
    protected override void Awake()
    {
        base.Awake();
        InputSource = new PlayerInputSource();
    }
}
