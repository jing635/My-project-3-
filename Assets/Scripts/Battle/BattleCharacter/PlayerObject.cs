using UnityEngine;
/// <summary>
/// 场上的玩家角色。playerIndex 0 = 左，1 = 右，两边画面一致。
/// </summary>
public class PlayerObject : RoleObject
{
    [Header("动画状态机")]
    public Animator animator;
    [Header("身份（LoadingPanel 填）")]
    public int playerIndex = -1;
    public bool isLocal;
    public CharacterData Info;
    [Header("替身（K 键）")]
    public float substituteDistance = 1.2f;   // 落到敌人身后多远
    public float substituteInvincible = 2f;   // 碰撞盒消失多久
    public float substituteCd = 15f;  
    private float substituteReadyTime; 
    public float SubstituteCdRemain
    {
        get { return Mathf.Max(0f, substituteReadyTime - SimTime.Time); }
    }
    public float SubstituteCdRatio
    {
        get { return substituteCd <= 0f ? 0f : Mathf.Clamp01(SubstituteCdRemain / substituteCd); }
    }
    public bool IsSubstituteReady
    {
        get { return SimTime.Time >= substituteReadyTime && chakraBeans > 0; }
    }
    /// <summary>新一小局 / 换人：技能 CD 和替身 CD 一起清空</summary>
    public void ResetAllCd()
    {
        ClearCd();
        substituteReadyTime = 0f;
    }
    protected override void Awake()
    {
        base.Awake();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        inputSource = null;                   // 谁吃键盘等 Apply 再定
    }
    /// <summary>LoadingPanel 的协程里调用：身份 + 状态机</summary>
    public void Apply(CharacterData info, int index, RuntimeAnimatorController controller)
    {
        Info = info;
        playerIndex = index;
        
        user = BattleInfo.GetUserByIndex(index);
        isLocal = (user == BattleInfo.MyUser);
        if (info != null) roleId = info.CharacterId;
        if (animator != null && controller != null)
            animator.runtimeAnimatorController = controller;
        SetFacing(index == 0 ? 1f : -1f);
        inputSource = isLocal ? new PlayerInputSource() : null;
        
        ClearCd();   
        substituteReadyTime = 0f;  
        ResetPosition(); 
        ResetHp();   
    }
    public override void Tick(RoleInput input)
    {
        base.Tick(input);
        if (currentInput.substitute)
            Substitution();
    }
    /// <summary>
    /// 替身：瞬移到敌人身后，并让碰撞盒消失 substituteInvincible 秒。
    /// 无敌期间 CheckDmg 检测不到，也打不掉血。
    /// </summary>
    public void Substitution()
    {
        if (!IsAlive) return;
        // CD 没好直接不响应
        if (!IsSubstituteReady) return;
        RoleObject enemy = Enemy;
        if (enemy == null || !enemy.IsAlive)
        {
            Debug.LogWarning("[PlayerObject] 替身失败：Enemy 没拖");
            return;
        }
        float behindX = enemy.transform.position.x - enemy.Facing * substituteDistance;
        transform.position = new Vector3(behindX, groundY, transform.position.z);
        SetFacing(enemy.transform.position.x - behindX);
        user.SpendChakra(1); 
        
        ResetToIdle();
        SetInvincible(substituteInvincible);
        substituteReadyTime = SimTime.Time + substituteCd;   // ← 进 CD
        Debug.Log("[PlayerObject] 替身：到 " + enemy.name + " 身后，CD " + substituteCd + " 秒");
    }
}