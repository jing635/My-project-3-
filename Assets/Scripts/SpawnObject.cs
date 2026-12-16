using UnityEngine;

/// <summary>
/// 召唤物：龙卷风之类。动画只是表现，判定和移动全由 Tick 驱动（保证两边逐帧一致）。
/// </summary>
public class SpawnObject : MonoBehaviour
{
    [Header("表现")]
    public Animator animator;

    [Header("判定")]
    public string dmgName = "";                   // 伤害表主键，比如 1.2.1
    public Vector2 hitBox = new Vector2(1.6f, 1.8f);
    public float hitInterval = 0.1f;              // 每 0.1 秒查一次，可以连续打多下

    [Header("会打到谁")]
    public bool hittable = true;

    private RoleObject caster;
    private float speed;
    private float life;
    private float dir = 1f;
    private float age;
    private float hitTimer;

    public void Launch(RoleObject from, float spd, float lifetime)
    {
        caster = from;
        speed = spd;
        life = lifetime;
        dir = from != null ? from.Facing : 1f;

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

        hitTimer += SimTime.Delta;
        if (hitTimer >= hitInterval)
        {
            hitTimer -= hitInterval;
            CheckHit();
        }

        return true;
    }

    private void CheckHit()
    {
        if (!hittable || string.IsNullOrEmpty(dmgName)) return;
        if (BattleInfo.dmgTable == null) return;

        CharacterDmg dmg;
        if (!BattleInfo.dmgTable.dataDic.TryGetValue(dmgName, out dmg) || dmg == null)
        {
            Debug.LogWarning("[SpawnObject] 伤害表里没有 " + dmgName);
            return;
        }

        var roles = FrameSyncMgr.Instance.Roles;
        float halfW = hitBox.x * 0.5f;
        float halfH = hitBox.y * 0.5f;

        for (int i = 0; i < roles.Count; i++)
        {
            RoleObject t = roles[i];
            if (t == null || t == caster) continue;
            if (!t.IsAlive || t.IsInvincible) continue;

            float dx = Mathf.Abs(t.transform.position.x - transform.position.x);
            float dy = Mathf.Abs(t.transform.position.y - transform.position.y);
            if (dx > halfW + t.bodyRadius) continue;
            if (dy > halfH + t.bodyRadius) continue;

            if (dmg.f_HitTime != 0f) t.OnHit(dmg, caster);
            else t.OnKnockUp(dmg, caster);
        }
    }
}