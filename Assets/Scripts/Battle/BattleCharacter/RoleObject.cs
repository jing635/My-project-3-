using UnityEngine;

public enum RoleState
{
    Idle,
    Run,
    Action,       // 所有招式统一进这里，具体哪招由 ActionData 决定
    Hurt,         // 平推受击
    KnockedUp,    // 击飞上升
    Falling,      // 下落
    KnockedDown,  // 倒地
    Dead
}

public class RoleObject : MonoBehaviour
{
    [Header("引用")]
    public Transform roleRoot;          // 挂 SpriteRenderer + Animator + DmgCheck 的子物体
    public RoleObject Enemy;

    [Header("角色")]
    public int roleId = 1;
    public int maxHp = 300;

    [Header("移动")]
    public float moveSpeed = 6f;

    [Header("受击 / 倒地")]
    public float hurtTime = 0.35f;
    public float knockedDownTime = 0.9f;
    public float gravity = -35f;
    public float groundY = 0f;
    public float bodyRadius = 0.5f;

    public RoleInputSource InputSource;

    // ---- 对外只读 ----
    public RoleState State { get; private set; } = RoleState.Idle;
    public int Hp { get; private set; }
    public bool IsAlive { get { return Hp > 0; } }
    public float Facing { get; private set; } = 1f;

    // ---- 内部 ----
    private SpriteRenderer roleRenderer;
    private Animator roleAnimator;

      private float stateTime;
    private float stateDuration;
    private bool comboQueued;

    private float vy;
    private bool onGround = true;

    private bool IsFree
    {
        get { return State == RoleState.Idle || State == RoleState.Run; }
    }
    private bool IsAction
    {
        get { return State == RoleState.Action; }
    }
   
    // ================== 生命周期 ==================

    protected virtual void Awake()
    {
        if (roleRoot == null) roleRoot = transform.Find("Character");

        roleRenderer = roleRoot.GetComponent<SpriteRenderer>();
        roleAnimator = roleRoot.GetComponent<Animator>();

       
   
        Hp = maxHp;
    }

        /// <summary>左边朝右（+1）、右边朝左（-1），同时翻贴图</summary>
    public void SetFacing(float facing)
    {
        Facing = facing >= 0f ? 1f : -1f;

        if (roleRoot != null)
        {
            Vector3 s = roleRoot.localScale;
            s.x = Mathf.Abs(s.x) * Facing;
            roleRoot.localScale = s;
        }
    }
}

   