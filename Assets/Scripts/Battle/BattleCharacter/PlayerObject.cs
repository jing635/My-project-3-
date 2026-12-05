using UnityEngine;

/// <summary>
/// 场上的玩家角色。BattleScene 里两个 player 各挂一个。
/// 谁在左谁在右只看服务器下发的 playerIndex：
///   playerIndex 0 = 场景左边，1 = 场景右边
/// 两边客户端看到的是同一幅画面，不做「我永远在左边」的镜像。
/// </summary>
public class PlayerObject : RoleObject
{
    [Header("动画状态机")]
    public Animator animator;                 // Character 子物体上的 Animator，不填会自动找

    [Header("战斗表（现在项目里只有 shouju1 这一套）")]
    [System.NonSerialized] public Container actionTable;
    [System.NonSerialized] public Container dmgTable;

    [Header("身份（LoadingPanel 的协程里填）")]
    public int playerIndex = -1;              // 0 左 / 1 右
    public bool isLocal;                      // 是不是我控制的那一个
    public CharacterData Info;                // 这个位置是哪个角色

    protected override void Awake()
    {
        base.Awake();

        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        InputSource = null;                   // 谁吃键盘等 Apply 再定
    }

    /// <summary>
    /// LoadingPanel 的协程里调用：身份 + 状态机 + 动画表 + 伤害表 一次贴上去。
    /// </summary>
    public void Apply(CharacterData info, int index,
                      RuntimeAnimatorController controller,
                      Container actions,
                      Container dmgs)
    {
        Info = info;
        playerIndex = index;
        isLocal = (index == BattleInfo.PlayerIndex);

        if (info != null) roleId = info.CharacterId;

        // 换状态机
        if (animator != null && controller != null)
            animator.runtimeAnimatorController = controller;

        // 挂表
        actionTable = actions;
        dmgTable = dmgs;

        // 左边朝右、右边朝左；只翻贴图，不动位置
        SetFacing(index == 0 ? 1f : -1f);

        // 只有我那一侧的 role 吃键盘（对面上哪来的输入后面接帧同步）
        InputSource = isLocal ? new PlayerInputSource() : null;

    }
}