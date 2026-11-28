using UnityEngine;

public enum RoleState
{
    Idle,       
    Run,        
    A1,          
    A2,         
    A3,          
    Skill1,
    Skill2,
    Skill3,
    BeAttacked,         // 平推受击
    KnockedUp,   // 击飞（上升）
    Falling,     // 下落
    KnockedDown, // 倒地
    Dead
}

public class RoleObject : MonoBehaviour
{
    [Header("引用")]
    public Transform roleRoot;              // 挂 SpriteRenderer + Animator 的子物体（叫 Character）
    public RoleObject Enemy;                // 对手，生成时赋值

    [Header("移动")]
    public float moveSpeed = 6f;

    [Header("动作时长（秒）—— 帧同步后这些必须进配置表")]
    public float a1Time = 0.28f;
    public float a2Time = 0.28f;
    public float a3Time = 0.42f;
    public float skillTime = 0.70f;
    public float hitTime = 0.32f;
    public float knockedDownTime = 0.90f;

    [Header("战斗")]
    public int maxHp = 300;
    public float knockUpSpeed = 9f;         // 击飞的初速度
    public float gravity = -35f;
    public float groundY = 0f;              // 地面高度

    // ---- 运行时 ----
    public RoleState State { get; private set; } = RoleState.Idle;
    public int Hp { get; private set; }
    public bool IsAlive { get { return Hp > 0; } }
    public float Facing { get; private set; } = 1f;

    private SpriteRenderer roleRenderer;
    private Animator roleAnimator;

    private float vy;                 // 竖直速度
    private bool onGround = true;
    private float stateTime;          // 当前状态已持续多久
    private float stateDuration;      // 该状态强制时长，0 = 无限（由物理决定）
    private int comboIndex;           // 0/1/2
    private bool comboQueued;         // 连段输入缓存

    // ---- 状态分类（把它们抽出来，比 if 套 if 清楚一百倍）----
    private bool IsAttacking
    {
        get { return State == RoleState.A1 || State == RoleState.A2 || State == RoleState.A3; }
    }
    private bool IsSkilling
    {
        get { return State == RoleState.Skill1 || State == RoleState.Skill2 || State == RoleState.Skill3; }
    }
    // 能不能移动 + 能不能发起新动作
    private bool IsFree
    {
        get { return State == RoleState.Idle || State == RoleState.Run; }
    }
    // 要不要计时自动退出
    private bool HasTimer
    {
        get { return IsAttacking || IsSkilling || State == RoleState.BeAttacked || State == RoleState.KnockedDown; }
    }

    // ================== 生命周期 ==================

    protected virtual void Awake()
    {
        if (roleRoot == null) roleRoot = transform.Find("Character");
        roleRenderer = roleRoot.GetComponent<SpriteRenderer>();
        roleAnimator = roleRoot.GetComponent<Animator>();
        Hp = maxHp;
    }

    protected virtual void Update()
    {
        RoleInput input = (InputSource != null)
            ? InputSource.GetInput(this, Enemy)
            : default(RoleInput);

        Tick(input, Time.deltaTime);
    }

    /// <summary>输入源。玩家 = PlayerInputSource，AI = AIInputSource</summary>
    public RoleInputSource InputSource;

    // ================== 主循环 ==================

    public void Tick(RoleInput input, float dt)
    {
        if (State == RoleState.Dead) return;

        stateTime += dt;

        // ---- 1. 计时状态到点 ----
        if (HasTimer && stateTime >= stateDuration)
            EndTimedState();

        // ---- 2. 物理（重力、落地）----
        ApplyGravity(dt);

        // ---- 3. 动作中：屏蔽一切输入 ----
        if (!IsFree)
        {
            // 平A 期间允许缓存连段输入
            if (IsAttacking && stateTime > stateDuration * 0.4f && input.attack)
                comboQueued = true;

            if (roleAnimator.GetAnimatorTransitionInfo(0).IsName("skill1"))
            {
                Vector2 p = transform.position;
                p.x += input.horizontal * moveSpeed * dt;
                p.y += input.vertical  * moveSpeed * dt;
                transform.position = p;
            }
            return;
        }
        if (!onGround) return;          // 被击飞过程中不会进 IsFree

        // ---- 4. 自由状态：先判断动作 ----
        if (input.skill1) { EnterSkill(RoleState.Skill1); return; }
        if (input.skill2) { EnterSkill(RoleState.Skill2); return; }
        if (input.skill3) { EnterSkill(RoleState.Skill3); return; }
        if (input.attack) { EnterAttack(0); return; }

        // ---- 5. 移动 ----
        if (input.horizontal != 0f || input.vertical != 0)
        {
            Facing = Mathf.Sign(input.horizontal);
            Vector2 p = transform.position;
            p.x += input.horizontal * moveSpeed * dt;
            p.y += input.vertical  * moveSpeed * dt;
            transform.position = p;
            SetState(RoleState.Run);
        }
        else
        {
            SetState(RoleState.Idle);
        }

        // 朝向
        if (roleRenderer != null) roleRenderer.flipX = Facing < 0f;
    }

    // ================== 动作入口 ==================

    private void EnterAttack(int index)
    {
        comboIndex = index;
        comboQueued = false;
        float dur = index == 0 ? a1Time : (index == 1 ? a2Time : a3Time);
        SetState(RoleState.A1 + index, dur);
        HitCheck();          // 命中判定，见阶段 4
    }

    private void EnterSkill(RoleState s)
    {
        SetState(s, skillTime);
        HitCheck();
    }

    private void EndTimedState()
    {
        // 平A 结束：有缓存就连下一段
        if (IsAttacking)
        {
            if (comboQueued && comboIndex < 2)
            {
                EnterAttack(comboIndex + 1);
                return;
            }
            comboIndex = 0;
        }

        SetState(RoleState.Idle);
    }

    // ================== 受击 ==================

    /// <summary>被普通攻击打中：平推（小硬直 + 后退）</summary>
    public void TakeHit(int damage, float fromX)
    {
        if (!IsAlive) return;

        Hp -= damage;
        Facing = transform.position.x > fromX ? 1f : -1f;

        if (Hp <= 0)
        {
            Hp = 0;
            SetState(RoleState.Dead);
            return;
        }

        // 平推：往后挪一点点
        Vector3 p = transform.position;
        p.x += (transform.position.x > fromX ? 1f : -1f) * 0.25f;
        transform.position = p;

        SetState(RoleState.BeAttacked, hitTime);
    }

    /// <summary>被击飞：挑空</summary>
    public void TakeKnockUp(int damage, float fromX)
    {
        if (!IsAlive) return;

        Hp -= damage;
        Facing = transform.position.x > fromX ? 1f : -1f;

        if (Hp <= 0)
        {
            Hp = 0;
            SetState(RoleState.Dead);
            return;
        }

        vy = knockUpSpeed;
        onGround = false;
        SetState(RoleState.KnockedUp);
    }

    // ================== 物理 ==================

    private void ApplyGravity(float dt)
    {
        if (onGround) return;

        vy += gravity * dt;

        Vector3 p = transform.position;
        p.y += vy * dt;

        if (p.y <= groundY)
        {
            p.y = groundY;
            vy = 0f;
            onGround = true;

            // 落地 → 倒地
            if (State == RoleState.KnockedUp || State == RoleState.Falling)
                SetState(RoleState.KnockedDown, knockedDownTime);
        }
        else if (State == RoleState.KnockedUp && vy <= 0f)
        {
            // 到最高点，开始下落
            SetState(RoleState.Falling);
        }

        transform.position = p;
    }

    // ================== 状态切换 ==================

    protected void SetState(RoleState s, float duration = 0f)
    {
        if (State == s && duration <= 0f) return;

        State = s;
        stateTime = 0f;
        stateDuration = duration;
        PlayAnim(s);
    }

    protected virtual void PlayAnim(RoleState s)
    {
        if (roleAnimator == null) return;
        roleAnimator.Play(AnimName(s), 0, 0f);
    }

    // 状态名 → 动画名。跟你的 clip 一一对应
    private static string AnimName(RoleState s)
    {
        switch (s)
        {
            case RoleState.Idle:        return "idle";
            case RoleState.Run:         return "run";
            case RoleState.A1:          return "1a";
            case RoleState.A2:          return "2a";
            case RoleState.A3:          return "3a";
            case RoleState.Skill1:      return "skill1";
            case RoleState.Skill2:      return "skill2";
            case RoleState.Skill3:      return "skill3";
            case RoleState.BeAttacked:         return "be attacked";
            case RoleState.KnockedUp:   return "knocked up";
            case RoleState.Falling:     return "falling";
            case RoleState.KnockedDown: return "knocked down";
            case RoleState.Dead:        return "dead";
            default:                    return "idle";
        }
    }

    // ================== 命中判定（阶段 4 再填）==================

    protected virtual void HitCheck()
    {
        // 现在先空着。等做了攻击盒再实现：
        // 1. 算出攻击盒位置（面前 X 距离）
        // 2. 和 Enemy 的受击盒比对
        // 3. 命中 → Enemy.TakeHit / TakeKnockUp
    }
}