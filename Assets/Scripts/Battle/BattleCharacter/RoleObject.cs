using System.Collections.Generic;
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
    public float knockedDownTime = 0.9f;
    public float gravity = -35f;
    public float groundY = 0f;
    public float standUpInvincible = 2f;    


    [Header("招式 id（CharacterAction 的主键，或只写后半段）")]
    public string attackActionId ="1.1";   // 平A 起手：表里的 1.1.1
    public string skill1ActionId = "2";       // 会解析成 1.2
    public string skill2ActionId = "3";       // 1.3
    public string skill3ActionId = "4";       // 1.4

    [Header("无敌表现（alpha 设 1 就是不透明）")]
    [Range(0f, 1f)] public float invincibleAlpha = 0.45f;

    public RoleInputSource inputSource;

    [System.NonSerialized] public int chakraBeans;

/// <summary>每次起手 +1，用来判断"这次施法已经给过豆没有"</summary>
    public int castId { get; private set; }

    private int beanGivenCast = -1;      // 哪个 castId 已经发过豆

    public bool IsFullChakra { get { return chakraBeans >= BattleInfo.MaxChakra; } }


    // ---- 对外只读 ----
    public RoleState State { get; private set; } = RoleState.Idle;
    public int Hp { get; private set; }
    public bool IsAlive { get { return Hp > 0; } }
     /// <summary>胸口位置（飘伤害数字用）：把击飞抬起来的高度也算进去</summary>
    public Vector3 ChestPos { get { return transform.position + Vector3.up * (1.6f + airY); } }
    public float Facing { get; private set; } = 1f;
    public bool IsInvincible { get { return SimTime.Time < invincibleEndTime; } }
    /// <summary>当前在放的技能：0 = 不是技能，1/2/3 = 技能1/2/3</summary>
    public int CurrentSkillSlot { get; private set; }
    public int defense
    {
        get
        {
            if (State != RoleState.Skill) return 0;      // 待机、跑、平A、受击、击飞都是 0

            if (CurrentSkillSlot == 3) return 2;
            if (CurrentSkillSlot == 1 || CurrentSkillSlot == 2) return 1;

            return 0;
        }
    }

    // ---- 内部 ----
    protected RoleInput currentInput;

    private SpriteRenderer roleRenderer;
    private Animator roleAnimator;

    private float stateTime;
    private float stateDuration;

    private float hurtDir;
    private float hurtSpeed;

    private Vector2 velocity;

    private Vector3 startPos;          // 进场景时的位置，新开一局复位用

    // 击飞/下落只作用在 Character（带碰撞盒的子物体）上，根节点 Player 留在地面
    private float airY;                // 当前离地高度，0 = 站在地上
    private Vector3 roleRootLocalPos;  // Character 的初始 localPosition

    private CharacterAction currentAction;
    private bool comboQueued;
    private bool spawnDone;          // 本段动作的召唤物是否已经放过

    private float invincibleEndTime;
    private bool invincibleVisual;

    // 招式 CD：key = 解析后的主键（"1.2"），value = 可以再用的时间点
    private Dictionary<string, float> cdReadyTime = new Dictionary<string, float>();

    private bool IsFree { get { return State == RoleState.Idle || State == RoleState.Run; } }

    private bool HasNextCombo
    {
        get
        {
            return currentAction != null
                && !string.IsNullOrEmpty(currentAction.f_nextCombo)
                && currentAction.f_nextCombo != "0";
        }
    }

    // ================== 生命周期 ==================

    protected virtual void Awake()
    {
        if (roleRoot == null) roleRoot = transform.Find("Character");

        if (roleRoot != null)
        {
            roleRenderer = roleRoot.GetComponent<SpriteRenderer>();
            roleAnimator = roleRoot.GetComponent<Animator>();
            roleRootLocalPos = roleRoot.localPosition;
        }
        

        if (groundY == 0f) groundY = transform.position.y;

        startPos = transform.position;

        Hp = maxHp;
    }

    /// <summary>由 FrameSyncMgr 每帧调一次（dt 固定 = SimTime.Delta）</summary>
    public virtual void Tick(RoleInput input)
    {
        if (invincibleVisual &&SimTime.Time >= invincibleEndTime)
            SetInvincibleVisual(false);

        if (State == RoleState.Dead) return;

        currentInput = input;  
        stateTime +=SimTime.Delta;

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
                ApplyGravity(SimTime.Delta);
                break;

            case RoleState.KnockedDown:
                if (stateTime >= stateDuration)
                {
                    SetState(IsAlive ? RoleState.Idle : RoleState.Dead);

                    // 起身无敌：和替身一样，碰撞盒消失 + 半透明，打不到也掉不了血
                    if (IsAlive) SetInvincible(standUpInvincible);
                }
                break;
        }

        bool airborne = State == RoleState.KnockedUp || State == RoleState.Falling;

        transform.position = airborne
            ? BattleBounds.ClampX(transform.position)
            : BattleBounds.Clamp(transform.position);
    }


    // ================== 自由行动 ==================

    private void UpdateFree()
    {
        if (currentInput.attack) { PlayAction(attackActionId, RoleState.Atk); return; }

        // 技能要 CD 好了才能放
        if (currentInput.skill1 && IsCdReady(skill1ActionId)) { PlayAction(skill1ActionId, RoleState.Skill); return; }
        if (currentInput.skill2 && IsCdReady(skill2ActionId)) { PlayAction(skill2ActionId, RoleState.Skill); return; }
        if (currentInput.skill3 && IsFullChakra && IsCdReady(skill3ActionId)) { PlayAction(skill3ActionId, RoleState.Skill); return; }

        float h = currentInput.horizontal;
        float v = currentInput.vertical;

        if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
        {
            Move(h, v);
            SetState(RoleState.Run);
        }
        else
        {
            SetState(RoleState.Idle);
        }
    }

    private void Move(float horizontal, float vertical)
    {
        transform.position += new Vector3(horizontal * moveSpeed *SimTime.Delta,
                                          vertical * moveSpeed *SimTime.Delta, 0f);

        // 只按上下的时候别把朝向翻来翻去
        if (Mathf.Abs(horizontal) > 0.01f) SetFacing(horizontal);
    }

    // ================== 平A / 技能 ==================

    private void UpdateAction()
    {
        if (currentAction == null) { SetState(RoleState.Idle); return; }

        // 平A 期间可以接技能（要 CD 好了，打断平A）
        if (State == RoleState.Atk)
        {
            if (currentInput.skill1 && IsCdReady(skill1ActionId)) { PlayAction(skill1ActionId, RoleState.Skill); return; }
            if (currentInput.skill2 && IsCdReady(skill2ActionId)) { PlayAction(skill2ActionId, RoleState.Skill); return; }
            if (currentInput.skill3 && IsFullChakra && IsCdReady(skill3ActionId)) { PlayAction(skill3ActionId, RoleState.Skill); return; }
        }

        bool canMove = currentAction.f_canMove == 1;

        if (canMove)
        {
            float h = currentInput.horizontal;
            float v = currentInput.vertical;
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
                Move(h, v);
        }
        else if (State == RoleState.Atk && Mathf.Abs(currentInput.horizontal) > 0.01f)
        {
            // 平A 不能移动，但能转身，决定下一段打哪边
            SetFacing(currentInput.horizontal);
        }

        if (State == RoleState.Atk && HasNextCombo && currentInput.attack)
            comboQueued = true;

        if (comboQueued && HasNextCombo)
        {
            float windowStart = currentAction.f_duration - currentAction.f_comboWindow;
            if (stateTime >= windowStart)
            {
                PlayAction(currentAction.f_nextCombo, RoleState.Atk);
                return;
            }
        }

         // ===== 召唤物 =====
        if (!spawnDone && !string.IsNullOrEmpty(currentAction.f_spawn) && stateTime >= currentAction.f_spawnDelay)
        {
            spawnDone = true;
            SpawnMgr.Spawn(currentAction, this);
        }

        if (stateTime >= currentAction.f_duration)
            SetState(RoleState.Idle);

    }

    private void PlayAction(string actionId, RoleState state)
    {
        string key = ResolveKey(actionId);
        if (key == null)
        {
            Debug.LogWarning("[RoleObject] 招式表里没有 action=" + actionId + "（角色 " + roleId + "）");
            return;
        }

        CharacterAction action = BattleInfo.actionTable.dataDic[key];

        currentAction = action;
        comboQueued = false;
        spawnDone = false; 

        castId++; 

        if (key == ResolveKey(skill1ActionId)) CurrentSkillSlot = 1;
        else if (key == ResolveKey(skill2ActionId)) CurrentSkillSlot = 2;
        else if (key == ResolveKey(skill3ActionId)) CurrentSkillSlot = 3;
        else CurrentSkillSlot = 0;

        // 技能3 吃掉全部豆
        if (CurrentSkillSlot == 3) chakraBeans = 0;

        // CD 从起手开始算（f_cd = 0 的技能/平A 不进 CD）
        if (action.f_cd > 0f)
            cdReadyTime[key] =SimTime.Time + action.f_cd;

        SetState(state, action.f_duration);

        if (roleAnimator != null && !string.IsNullOrEmpty(action.f_anim))
        {
            if (roleAnimator.HasState(0, Animator.StringToHash(action.f_anim)))
                roleAnimator.Play(action.f_anim, 0, 0f);
            else
                Debug.LogWarning("[RoleObject] 状态机里没有动画 " + action.f_anim + "（action " + key + "）");
        }
    }

    /// <summary>"1.1.2" 直接用；"2" 补成 "1.2"</summary>
    private string ResolveKey(string actionId)
    {
        if (BattleInfo.actionTable == null || string.IsNullOrEmpty(actionId)) return null;

        if (BattleInfo.actionTable.dataDic.ContainsKey(actionId)) return actionId;

        string full = roleId + "." + actionId;
        if (BattleInfo.actionTable.dataDic.ContainsKey(full)) return full;

        return null;
    }

    // ================== CD ==================

    /// <summary>还剩多少秒（0 = 好了）</summary>
    public float GetCdRemain(string actionId)
    {
        string key = ResolveKey(actionId);
        if (key == null) return 0f;

        float ready;
        if (!cdReadyTime.TryGetValue(key, out ready)) return 0f;

        return Mathf.Max(0f, ready -SimTime.Time);
    }

    public bool IsCdReady(string actionId)
    {
        return GetCdRemain(actionId) <= 0f;
    }

    /// <summary>0 = 好了，1 = 刚进 CD，给 UI 画扇形用</summary>
    public float GetCdRatio(string actionId)
    {
        string key = ResolveKey(actionId);
        if (key == null) return 0f;

        float ready;
        if (!cdReadyTime.TryGetValue(key, out ready)) return 0f;

        float cd = BattleInfo.actionTable.dataDic[key].f_cd;
        if (cd <= 0f) return 0f;

        return Mathf.Clamp01((ready -SimTime.Time) / cd);
    }

    /// <summary>换人 / 重新开局清 CD</summary>
    public void ClearCd()
    {
        cdReadyTime.Clear();
    }

    /// <summary>加豆（不超过上限）</summary>
    public void AddChakra(int count = 1)
    {
        if (count <= 0 || IsFullChakra) return;
        chakraBeans = Mathf.Min(BattleInfo.MaxChakra, chakraBeans + count);
    }

    /// <summary>
    /// 这次施法命中 → 加一颗豆。近战判定和召唤物命中都走这里。
    /// skillSlot：这次放的技能槽位；cast：施法编号（召唤物生成时记下的）
    /// </summary>
    public void GainChakraOnHit(int skillSlot, int cast)
    {
        if (skillSlot != 1 && skillSlot != 2) return;   // 只有技能1/2
        if (beanGivenCast == cast) return;              // 这次施法已经给过

        beanGivenCast = cast;
        AddChakra(1);
    }

    /// <summary>近战判定用：直接拿自己当前这次施法</summary>
    public void GainChakraOnHit()
    {
        GainChakraOnHit(CurrentSkillSlot, castId);
    }

    // ================== 受击 ==================

    private void UpdateHurt()
    {
        transform.position += new Vector3(hurtDir * hurtSpeed *SimTime.Delta, 0f, 0f);

        if (stateTime >= stateDuration)
            SetState(RoleState.Idle);
    }

    public void OnHit(CharacterDmg dmg, RoleObject attacker = null)
    {
        if (dmg == null || !IsAlive) return;

        Hp = Mathf.Max(0, Hp - dmg.f_damage);

        DmgTextTool.Show(dmg.f_damage, ChestPos);

        if (Hp <= 0)
        {
            SetState(RoleState.Dead);
            return;
        }

        int atkLev = dmg.f_lev <= 0 ? 1 : dmg.f_lev;     // 表里没填就按 1 级算
        if (atkLev - defense <= 0)
        {
            // 霸体：只掉血、不进入受击、不位移
            return;
        }

        hurtDir = DirectionFrom(attacker);
        hurtSpeed = dmg.f_HitTime > 0f ? dmg.f_HitDis / dmg.f_HitTime : 0f;

        velocity = Vector2.zero;
        currentAction = null;
        comboQueued = false;

        SetState(RoleState.Hurt, Mathf.Max(0.05f, dmg.f_HitTime));
    }

    public void OnKnockUp(CharacterDmg dmg, RoleObject attacker = null)
    {
        if (dmg == null || !IsAlive) return;

        Hp = Mathf.Max(0, Hp - dmg.f_damage);

        DmgTextTool.Show(dmg.f_damage, ChestPos);

        int atkLev = dmg.f_lev <= 0 ? 1 : dmg.f_lev;
        if (atkLev - defense <= 0) return;      // 霸体：不击飞，但血已经扣了

        Vector2 knock = ParseKnockUp(dmg.f_KnockedUp);
        float dir = DirectionFrom(attacker);

        velocity = new Vector2(Mathf.Abs(knock.x) * dir, knock.y);

        currentAction = null;
        comboQueued = false;

        SetState(RoleState.KnockedUp);
    }

    /// <summary>"0，10" / "0,10" 都认</summary>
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

    private float DirectionFrom(RoleObject attacker)
    {
        if (attacker == null) return -Facing;
        float dir = Mathf.Sign(transform.position.x - attacker.transform.position.x);
        return Mathf.Approximately(dir, 0f) ? -Facing : dir;
    }

    public void ApplyGravity(float deltaTime)
    {
        velocity.y += gravity * deltaTime;

        // X 位移给根节点（整个人横着飞出去），Y 位移给 Character（带碰撞盒的那层往上升）
        transform.position += new Vector3(velocity.x * deltaTime, 0f, 0f);
        airY += velocity.y * deltaTime;

        if (airY <= 0f)
        {
            airY = 0f;
            ApplyAirOffset();

            velocity = Vector2.zero;
            SetState(RoleState.KnockedDown, knockedDownTime);
        }
        else
        {
            ApplyAirOffset();

            if (velocity.y <= 0f && State == RoleState.KnockedUp)
                SetState(RoleState.Falling);
        }
    }

    /// <summary>
    /// 把"离地高度"应用到 Character 子物体上（攻击判定的碰撞盒也在它身上）。
    /// 根节点 Player 不再动 Y：脚底的 Square 留在地上，Bounds / 摄像机也只跟着走位走。
    /// </summary>
    private void ApplyAirOffset()
    {
         if (roleRoot == null) return;

        // 注意：Player 根节点是 5 倍缩放，改 localPosition 会被放大 5 倍（人就飞太高了）。
        // 所以先把 Character 的基准位置换成世界坐标，再用世界单位把 airY 加上去。
        roleRoot.position = transform.TransformPoint(roleRootLocalPos) + Vector3.up * airY;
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

        if (changed && roleAnimator != null && roleAnimator.runtimeAnimatorController != null)
        {
            string anim = newState.ToString();
            if (roleAnimator.HasState(0, Animator.StringToHash(anim)))
                roleAnimator.Play(anim);
        }

        if (changed && (newState == RoleState.Idle || newState == RoleState.Run))
            CurrentSkillSlot = 0;
    }

    public void ResetToIdle()
    {
        velocity = Vector2.zero;
        airY = 0f;
        ApplyAirOffset();
        currentAction = null;
        comboQueued = false;
        SetState(RoleState.Idle);
    }

    public void SetInvincible(float duration)
    {
        invincibleEndTime =SimTime.Time + duration;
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

    /// <summary>换人 / 重新上场：回满血、回到 Idle（Hp 只有 Awake 会赋值，换人必须手动重置）</summary>
    public void ResetHp()
    {
        Hp = maxHp;
        ResetToIdle();
    }

    /// <summary>新开一局：位置和物理状态复位到进场景时的样子</summary>
    public void ResetPosition()
    {
        transform.position = startPos;

        airY = 0f;
        ApplyAirOffset();

        velocity = Vector2.zero;
        hurtDir = 0f;
        hurtSpeed = 0f;

        currentAction = null;
        comboQueued = false;
        spawnDone = false;
    }

    /// <summary>本小局时间到判负：直接按死亡处理，走正常的换人 / 结算流程</summary>
    public void Kill()
    {
        if (!IsAlive) return;
        Hp = 0;
    }
}