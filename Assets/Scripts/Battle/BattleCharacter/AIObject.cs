public class AIObject : RoleObject
{
    protected override void Awake()
    {
        base.Awake();
        inputSource = new AIInputSource();
    }
}