using UnityEngine;

public abstract class RoleInputSource
{
    public abstract RoleInput GetInput(RoleObject self, RoleObject enemy);
}

// 玩家：读键盘
public class PlayerInputSource : RoleInputSource
{   
    private static RoleInput pending;
    public static void Poll()
    {
        pending.horizontal = Input.GetAxisRaw("Horizontal");
        pending.vertical = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(KeyCode.J)) pending.attack = true;
        if (Input.GetKeyDown(KeyCode.U)) pending.skill1 = true;
        if (Input.GetKeyDown(KeyCode.I)) pending.skill2 = true;
        if (Input.GetKeyDown(KeyCode.O)) pending.skill3 = true;
        if (Input.GetKeyDown(KeyCode.K)) pending.substitute = true;
    }


    /// <summary>取走累计的按键（清掉边沿，方向保留）</summary>
    public static RoleInput Take()
    {
        RoleInput i = pending;

        pending.attack = false;
        pending.skill1 = false;
        pending.skill2 = false;
        pending.skill3 = false;
        pending.substitute = false;

        return i;
    }

    public static void Clear()
    {
        pending = default(RoleInput);
    }

    public override RoleInput GetInput(RoleObject self, RoleObject enemy) { return Take(); }
}
