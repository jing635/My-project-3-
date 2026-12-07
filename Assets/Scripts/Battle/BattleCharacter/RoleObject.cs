using UnityEngine;

public enum RoleState
{
    Idle,
    Run,
    Atk,       
    Skill,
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

    [Header("角色")]
    public int roleId = 1;
    public int maxHp = 300;

    [Header("移动")]
    public float moveSpeed = 6f;

    [Header("受击 / 倒地")]
    public float knockedDownTime = 0.9f;
    public float gravity = -35f;
    public float knockUpSpeedX;
    public float knockUpSpeedY;
    public float groundY = 0f;


    public RoleInputSource inputSource;

    public RoleState State = RoleState.Idle;
    public int Hp { get; private set; }
    public bool IsAlive { get { return Hp > 0; } }
    public float Facing { get; private set; } = 1f;

    // ---- 内部 ----
    private SpriteRenderer roleRenderer;
    private Animator roleAnimator;

      private float stateTime;
    private float stateDuration;
    private bool comboQueued;

    private bool onGround = true;

    private bool IsFree
    {
        get { return State == RoleState.Idle || State == RoleState.Run; }
    }
    private bool IsAction
    {
        get { return State == RoleState.Atk || State == RoleState.Skill; }
    }
    private bool IsSkill
    {
        get { return State == RoleState.Skill; }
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
        onGround = transform.position.y <= groundY;
        if (!onGround && !IsAction)
            ApplyGravity(Time.deltaTime);

        stateTime += Time.deltaTime;
        if (stateDuration > 0f && stateTime >= stateDuration)
        {
            // 状态结束，回到 Idle
            SetState(RoleState.Idle);
        }

        if (inputSource != null)
        {
            RoleInput input = inputSource.GetInput(this, null);
            if(!IsFree && !IsSkill)
            
        }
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

    //受击平推
    public void OnHit(CharacterDmg dmg)
    {
        if (dmg == null) return;

        Hp -= dmg.f_damage;
        if (Hp <= 0)
        {
            Hp = 0;
            SetState(RoleState.Dead);
        }
        else
        {
            
        }
    }

    //受击击飞
    public void OnKnockUp(CharacterDmg dmg)
    {
        if (dmg == null) return;

        float knockUpX = float.Parse(dmg.f_KnockedUp.Split(',')[0]);
        float knockUpY = float.Parse(dmg.f_KnockedUp.Split(',')[1]);
        Hp -= dmg.f_damage;
        if (Hp <= 0)
        {
            Hp = 0;
            SetState(RoleState.Dead, 0f);
        }
        else
        {
            
        }
    }

    //模拟重力
    public void ApplyGravity(float deltaTime)
    {
        if (State == RoleState.KnockedUp || State == RoleState.Falling)
        {
            Vector2 pos = transform.position;
            pos.y += gravity * deltaTime;
            transform.position = pos;

            if (pos.y <= groundY)
            {
                pos.y = groundY;
                transform.position = pos;
                SetState(RoleState.KnockedDown, knockedDownTime);
                onGround = true;
            }
        }
    }

    public void SetState(RoleState newState, float duration = 0f)
    {
        State = newState;
        stateTime = 0f;
        stateDuration = duration;

        // 播放动画
        if (roleAnimator != null)
        {
            string animName = newState.ToString();
            roleAnimator.Play(animName);
        }
    }
}

   