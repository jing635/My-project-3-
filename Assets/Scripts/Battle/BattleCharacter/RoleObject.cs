using UnityEngine;

public enum RoleState
{
    Idle,
    Run,
    Atk,          // 平A
    Skill,        // 技能
    Hurt,         // 平推受击
    KnockedUp,    // 击飞上升
    Falling,      // 下落
    KnockedDown,  // 倒地
    Dead
}

public class RoleObject : MonoBehaviour
{
    [Header("引用")]
    public Transform roleRoot;          // 挂 SpriteRenderer + Animator + CheckDmg 的子物体
    public RoleObject Enemy;            // 对面那个

    [Header("角色")]
    public int roleId = 1;
    public int maxHp = 300;

    [Header("移动")]
    public float moveSpeed = 6f;

    [Header("受击 / 倒地")]
    public float knockedDownTime = 0.9f;   // 倒地多久爬起来
    public float gravity = -35f;
    public float groundY = 0f;             // 0 = 用出生点的高度

    [Header("招式 id（对应 CharacterAction 的 f_id）")]
    public int attackActionId = 1;         // 1a 起手
    public int skill1ActionId = 2;
    public int skill2ActionId = 3;
    public int skill3ActionId = 4;

    [Header("无敌表现")]
    [Range(0f, 1f)] public float invincibleAlpha = 0.45f;

    public RoleInputSource inputSource;

    // ---- 对外只读 ----
    public RoleState State { get; private set; } = RoleState.Idle;
    public int Hp { get; private set; }
    public bool IsAlive { get { return Hp > 0; } }
    public float Facing { get; private set; } = 1f;
    public bool IsInvincible { get { return Time.time < invincibleEndTime; } }


    // ---- 内部 ----
    protected RoleInput currentInput;

    private SpriteRenderer roleRenderer;
    private Animator roleAnimator;

    private float stateTime;
    private float stateDuration;

    private float hurtDir;
    private float hurtSpeed;

    private Vector2 velocity;            // 击飞速度

    private CharacterAction currentAction;
    private bool comboQueued;

    private float invincibleEndTime;
    private bool invincibleVisual;

    private bool IsFree { get { return State == RoleState.Idle || State == RoleState.Run; } }

    // ================== 生命周期 ==================

    protected virtual void Awake()
    {
        if (roleRoot == null) roleRoot = transform.Find("Character");

        if (roleRoot != null)
        {
            roleRenderer = roleRoot.GetComponent<SpriteRenderer>();
            roleAnimator = roleRoot.GetComponent<Animator>();
        }

        if (groundY == 0f) groundY = transform.position.y;

        Hp = maxHp;
    }

    protected virtual void Update()
    {
        if (State == RoleState.Dead) return;


        currentInput = ReadInput();
        stateTime += Time.deltaTime;

        switch (State)
        {
            case RoleState.Idle:
            case RoleState.Run:
                UpdateFree();
                break;

            case RoleState.Atk:
            case RoleState.Skill:
                UpdateAction();
                break;

            case RoleState.Hurt:
                UpdateHurt();
                break;

            case RoleState.KnockedUp:
            case RoleState.Falling:
                ApplyGravity(Time.deltaTime);
                break;

            case RoleState.KnockedDown:
                if (stateTime >= stateDuration)
                    SetState(IsAlive ? RoleState.Idle : RoleState.Dead);
                break;
        }
    }

    protected RoleInput ReadInput()
    {
        if (inputSource == null) return default(RoleInput);
        return inputSource.GetInput(this, Enemy);
    }

    // ================== 自由行动 ==================

    private void UpdateFree()
    {
        // 平A / 技能只能在自由状态起手
        if (currentInput.attack) { PlayAction(attackActionId, RoleState.Atk); return; }
        if (currentInput.skill1) { PlayAction(skill1ActionId, RoleState.Skill); return; }
        if (currentInput.skill2) { PlayAction(skill2ActionId, RoleState.Skill); return; }
        if (currentInput.skill3) { PlayAction(skill3ActionId, RoleState.Skill); return; }

        if (Mathf.Abs(currentInput.horizontal) > 0.01f)
        {
            Move(currentInput.horizontal);
            SetState(RoleState.Run);
        }
        else
        {
            SetState(RoleState.Idle);
        }
    }

    private void Move(float horizontal)
    {
        transform.position += new Vector3(horizontal * moveSpeed * Time.deltaTime, 0f, 0f);
        SetFacing(horizontal);
    }

    // ================== 平A / 技能 ==================

    private void UpdateAction()
    {
        if (currentAction == null) { SetState(RoleState.Idle); return; }

        bool canMove = currentAction.f_canMove == 1;

        if (canMove)
        {
            // f_canMove = 1 的招式可以边走边打
            if (Mathf.Abs(currentInput.horizontal) > 0.01f)
            {
                Move(currentInput.horizontal);
            }
        }
        else if (State == RoleState.Atk && Mathf.Abs(currentInput.horizontal) > 0.01f)
        {
            // 平A 不能移动，但能转身，决定下一段连招打哪边
            SetFacing(currentInput.horizontal);
        }

        // 连招缓存：平A 期间再按平A，等窗口开了接下一段
        if (State == RoleState.Atk && currentAction.f_nextCombo > 0 && currentInput.attack)
            comboQueued = true;

        if (comboQueued && currentAction.f_nextCombo > 0)
        {
            float windowStart = currentAction.f_duration - currentAction.f_comboWindow;
            if (stateTime >= windowStart)
            {
                PlayAction((int)currentAction.f_nextCombo, RoleState.Atk);
                return;
            }
        }

        if (stateTime >= currentAction.f_duration)
            SetState(RoleState.Idle);
    }

    private void PlayAction(int actionId, RoleState state)
    {
        CharacterAction action = FindAction(actionId);
        if (action == null)
        {
            Debug.LogWarning("[RoleObject] 招式表里没有 action=" + actionId + "（角色 " + roleId + "）");
            return;
        }

        currentAction = action;
        comboQueued = false;

        SetState(state, action.f_duration);

        if (roleAnimator != null)
            roleAnimator.Play(action.f_anim, 0, 0f);
    }

    /// <summary>表的主键是 "角色id.动作id"（1.1 / 1.4 …），没有就用纯动作 id</summary>
    private CharacterAction FindAction(int actionId)
    {
        if (BattleInfo.actionTable == null) return null;

        CharacterAction action;
        if (TryGetAction(roleId + "." + actionId, out action)) return action;  
        if (TryGetAction(actionId.ToString(), out action)) return action;               

        return null;
    }

    private static bool TryGetAction(string key, out CharacterAction action)
    {
        action = null;
        foreach (var kv in BattleInfo.actionTable.dataDic)
        {
            if (kv.Key == key)
            {
                action = kv.Value;
                return true;
            }
        }
        return false;
    }

    // ================== 受击 ==================

    private void UpdateHurt()
    {
        transform.position += new Vector3(hurtDir * hurtSpeed * Time.deltaTime, 0f, 0f);

        if (stateTime >= stateDuration)
            SetState(RoleState.Idle);
    }

    /// <summary>平推受击：扣血 + 僵直 + 往身后推</summary>
    public void OnHit(CharacterDmg dmg, RoleObject attacker = null)
    {
        if (dmg == null || !IsAlive) return;

        LastAttacker = attacker;
        Hp = Mathf.Max(0, Hp - dmg.f_damage);

        if (Hp <= 0)
        {
            SetState(RoleState.Dead);
            return;
        }

        hurtDir = DirectionFrom(attacker);
        hurtSpeed = dmg.f_HitTime > 0f ? dmg.f_HitDis / dmg.f_HitTime : 0f;

        velocity = Vector2.zero;
        currentAction = null;
        comboQueued = false;

        SetState(RoleState.Hurt, Mathf.Max(0.05f, dmg.f_HitTime));
    }

    /// <summary>击飞受击：扣血 + 抛物线，落地后倒地</summary>
    public void OnKnockUp(CharacterDmg dmg, RoleObject attacker = null)
    {
        if (dmg == null || !IsAlive) return;

        LastAttacker = attacker;
        Hp = Mathf.Max(0, Hp - dmg.f_damage);

        Vector2 knock = ParseKnockUp(dmg.f_KnockedUp);
        float dir = DirectionFrom(attacker);

        velocity = new Vector2(Mathf.Abs(knock.x) * dir, knock.y);

        currentAction = null;
        comboQueued = false;

        SetState(RoleState.KnockedUp);
    }

    private float DirectionFrom(RoleObject attacker)
    {
        if (attacker == null) return -Facing;
        float dir = Mathf.Sign(transform.position.x - attacker.transform.position.x);
        return Mathf.Approximately(dir, 0f) ? -Facing : dir;
    }

    /// <summary>重力：击飞上升 → 下落 → 落地进倒地，落地瞬间 x 速度归零</summary>
    public void ApplyGravity(float deltaTime)
    {
        velocity.y += gravity * deltaTime;

        Vector3 pos = transform.position + (Vector3)(velocity * deltaTime);

        if (pos.y <= groundY)
        {
            pos.y = groundY;
            transform.position = pos;

            velocity = Vector2.zero;               // 倒地，x 速度清零
            SetState(RoleState.KnockedDown, knockedDownTime);
        }
        else
        {
            transform.position = pos;

            if (velocity.y <= 0f && State == RoleState.KnockedUp)
                SetState(RoleState.Falling);
        }
    }

    private static Vector2 ParseKnockUp(string text)
    {
        if (string.IsNullOrEmpty(text)) return Vector2.zero;

        string[] parts = text.Replace('，', ',').Split(',');
        if (parts.Length < 2) return Vector2.zero;

        float x, y;
        float.TryParse(parts[0], out x);
        float.TryParse(parts[1], out y);
        return new Vector2(x, y);
    }

    // ================== 状态 / 通用 ==================

    public void SetState(RoleState newState, float duration = 0f)
    {
        bool changed = State != newState;

        State = newState;

        if (changed || duration > 0f)
        {
            stateTime = 0f;
            stateDuration = duration;
        }

        // 状态动画：有同名 state 才播，没有（比如 Atk）就交给 PlayAction 播 f_anim
        if (changed && roleAnimator != null && roleAnimator.runtimeAnimatorController != null)
        {
            string anim = newState.ToString();
            if (roleAnimator.HasState(0, Animator.StringToHash(anim)))
                roleAnimator.Play(anim);
        }
    }

    /// <summary>打断当前状态回到站立（替身用）</summary>
    public void ResetToIdle()
    {
        velocity = Vector2.zero;
        currentAction = null;
        comboQueued = false;
        SetState(RoleState.Idle);
    }

    /// <summary>无敌：关碰撞盒 + 半透明，时间到自动恢复</summary>
    public void SetInvincible(float duration)
    {
        invincibleEndTime = Time.time + duration;
        SetInvincibleVisual(true);
    }

    private void SetInvincibleVisual(bool on)
    {
        invincibleVisual = on;

        Collider2D[] cols = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = !on;

        if (roleRenderer != null)
        {
            Color c = roleRenderer.color;
            c.a = on ? invincibleAlpha : 1f;
            roleRenderer.color = c;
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
}