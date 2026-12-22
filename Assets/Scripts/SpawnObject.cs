
using UnityEngine;

/// <summary>
/// 召唤物：龙卷风之类。动画只是表现，判定和移动全由 Tick 驱动（保证两边逐帧一致）。
/// </summary>
public class SpawnObject : MonoBehaviour
{
    [Header("判定")]
    public string dmgName = "";                   // 伤害表主键，比如 1.2.1
    public Vector2 hitBox = new Vector2(1.6f, 1.8f);
    public float hitInterval = 0.5f;              // 每 0.1 秒查一次，可以连续打多下

    [Header("会打到谁")]
    public bool hittable = true;

    [Header("出生位置")]
    [Tooltip("在施法者脚底的基础上再往上抬多少。只影响画面，不影响命中判定。")]
    public float spawnYOffset = 1f;

    /// <summary>逻辑高度（地面）。命中判定算高度差用它，不受 spawnYOffset 影响，由 SpawnMgr 填。</summary>
    [System.NonSerialized] public float logicY;

    private RoleObject caster;
    private float speed;
    private float life;
    private float dir = 1f;
    private float age;
    private float hitTimer;
    private Animator animator;
    private int castSlot;        // 召唤时施法者放的是哪个技能（1/2/3）
    private int castToken;       // 召唤时施法者的 castId


    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    public void Launch(RoleObject from, float spd, float lifetime)
    {
        caster = from;
        speed = spd;
        life = lifetime;
        dir = from != null ? from.Facing : 1f;

        // 记下"这次施法"：召唤物晚一点命中时，技能动作可能已经结束了
        castSlot = from != null ? from.CurrentSkillSlot : 0;
        castToken = from != null ? from.castId : -1;

        age = 0f;
        hitTimer = 0f;

        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;

        if (animator != null) animator.Play(0, 0, 0f);
    }

    /// <summary>由 FrameSyncMgr 每帧调一次；返回 false = 该销毁了</summary>
    public bool Tick()
    {
        age += SimTime.Delta;
        if (age >= life) return false;

        if (speed != 0f)
            transform.position += new Vector3(dir * speed * SimTime.Delta, 0f, 0f);

        // ★ 和角色用同一套边界：贴到墙就停在墙边，不会飞出场外
        transform.position = BattleBounds.Clamp(transform.position);

        hitTimer += SimTime.Delta;
        if (hitTimer >= hitInterval)
        {
            hitTimer -= hitInterval;
            CheckHit();
        }

        return true;
    }

     /// <summary>和 CheckDmg 一样的碰撞盒判定</summary>
    private void CheckHit()
    {
        if (!hittable || string.IsNullOrEmpty(dmgName)) return;
        if (BattleInfo.dmgTable == null) { Debug.LogWarning("[SpawnObject] 伤害表没加载"); return; }

        CharacterDmg dmg;
        if (!BattleInfo.dmgTable.dataDic.TryGetValue(dmgName, out dmg) || dmg == null)
        {
            Debug.LogWarning("[SpawnObject] 伤害表里没有 " + dmgName);
            return;
        }

                // 召唤物自己的缩放是 1，但它是给 5 倍大的角色做的，判定要跟着施法者放大
        float roleScale = caster != null ? Mathf.Abs(caster.transform.lossyScale.x) : 1f;
        if (roleScale <= 0.0001f) roleScale = 1f;

        // 盒子优先用伤害表里的 f_Check_Range，没填就用 Inspector 的 hitBox
        float offsetX = 0f, offsetY = 0f;
        Vector2 size = hitBox * roleScale;            // ← 兜底框也乘

        if (!string.IsNullOrEmpty(dmg.f_Check_Range))
        {
            string[] strs = dmg.f_Check_Range.Replace('，', ',').Split(',');
            if (strs.Length >= 4)
            {
                float ox, oy, w, h;
                if (float.TryParse(strs[0], out ox)
                    && float.TryParse(strs[1], out oy)
                    && float.TryParse(strs[2], out w)
                    && float.TryParse(strs[3], out h)
                    && w > 0f && h > 0f)
                {
                    offsetX = ox * roleScale;                     
                    offsetY = oy * roleScale;                     
                    size = new Vector2(w, h) * roleScale;        
                }
            }
        }

        // 盒子按"逻辑高度"摆：spawnYOffset 只抬画面，不能把判定盒子跟着抬高
        Vector2 center = new Vector2(transform.position.x + offsetX, logicY + offsetY);

        // 我们靠 transform 移动，查之前先把 Transform 同步给 2D 物理，
        // 否则命中的是"上一次物理步"的位置。龙卷风 6 米/秒，差一帧就是 0.2 米。
        Physics2D.SyncTransforms();

        Collider2D[] colliders = Physics2D.OverlapBoxAll(center, size, 0f);

        for (int i = 0; i < colliders.Length; i++)
        {
            RoleObject target = colliders[i].GetComponentInParent<RoleObject>();
            if (target == null || target == caster) continue;

            // 死了、无敌（替身）都不吃伤害
            if (!target.IsAlive || target.IsInvincible) continue;

            // 倒地的人能不能被打：0 = 能扫地，1 = 不能（和 CheckDmg 同一套规则）
            if (target.State == RoleState.KnockedDown && dmg.f_sweep != 0) continue;

            // 高度差太大不算命中（跟逻辑高度比，画面抬高了也不影响）
            if (Mathf.Abs(target.transform.position.y - logicY) > dmg.f_distance) continue;

            if (dmg.f_HitTime != 0f)
            {
                if (target.State == RoleState.KnockedUp)
                    target.OnKnockUp(dmg, caster);
                else
                    target.OnHit(dmg, caster);
            }
            else
            {
                target.OnKnockUp(dmg, caster);
            }

            // 召唤物打中也给施法者加豆（一次施法只加一颗，里面自己判）
            if (caster != null)
                caster.GainChakraOnHit(castSlot, castToken);      // ← 新增
        }
    }
}