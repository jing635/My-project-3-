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

// AI：先做个"会靠近、会乱打"的版本，后面再升级
public class AIInputSource : RoleInputSource
{
    private float nextThinkTime;
    private RoleInput cached;

    public override RoleInput GetInput(RoleObject self, RoleObject enemy)
    {
        if (enemy == null || !enemy.IsAlive) return default(RoleInput);

        // 每 0.15 秒重新决策一次，别每帧乱跳
        if (Time.time < nextThinkTime) return cached;
        nextThinkTime = Time.time + 0.15f;

        RoleInput i = default(RoleInput);
        float dx = enemy.transform.position.x - self.transform.position.x;
        float dist = Mathf.Abs(dx);

        if (dist > 2.0f)
        {
            i.horizontal = Mathf.Sign(dx);
        }
        else
        {
            float r = Random.value;
            if      (r < 0.55f) i.attack = true;
            else if (r < 0.75f) i.skill1 = true;
            else if (r < 0.90f) i.skill2 = true;
            else                i.skill3 = true;

            // 偶尔往后撤
            if (Random.value < 0.15f) i.horizontal = -Mathf.Sign(dx);
        }

        cached = i;
        return i;
    }
}
