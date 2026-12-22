using UnityEngine;

public class CheckDmg : MonoBehaviour
{
    [Header("归属（不填自动往父物体找）")]
    public RoleObject role;

    private void Awake()
    {
        if (role == null) role = GetComponentInParent<RoleObject>();
    }

    public void Check(string dmgId)
    {
        if (role == null) { Debug.LogError("[CheckDmg] 没有 RoleObject"); return; }
        if (BattleInfo.dmgTable == null) { Debug.LogWarning("[CheckDmg] 伤害表没加载"); return; }

        CharacterDmg characterDmg;
        if (!BattleInfo.dmgTable.dataDic.TryGetValue(dmgId, out characterDmg) || characterDmg == null)
        {
            Debug.LogWarning("[CheckDmg] 伤害表里没有 " + dmgId);
            return;
        }

        if (string.IsNullOrEmpty(characterDmg.f_Check_Range))
        {
            Debug.LogWarning("[CheckDmg] " + dmgId + " 没有范围数据");
            return;
        }

        string[] strs = characterDmg.f_Check_Range.Replace('，', ',').Split(',');
        if (strs.Length < 4)
        {
            Debug.LogWarning("[CheckDmg] 范围格式不对：" + characterDmg.f_Check_Range);
            return;
        }

        float roleScale = Mathf.Abs(role.transform.lossyScale.x);
        if (roleScale <= 0.0001f) roleScale = 1f;

        float offsetX = float.Parse(strs[0]) * roleScale;
        float offsetY = float.Parse(strs[1]) * roleScale;
        float rectW   = float.Parse(strs[2]) * roleScale;
        float rectH   = float.Parse(strs[3]) * roleScale;

        Vector2 center = new Vector2(role.Facing == 1f ? offsetX : -offsetX, offsetY)
                       + (Vector2)role.transform.position;

        // ===== 调试：把判定框画出来（绿色，停留 0.5 秒）=====
        float hx = rectW * 0.5f;
        float hy = rectH * 0.5f;

        Vector3 lb = new Vector3(center.x - hx, center.y - hy, 0f);
        Vector3 lt = new Vector3(center.x - hx, center.y + hy, 0f);
        Vector3 rt = new Vector3(center.x + hx, center.y + hy, 0f);
        Vector3 rb = new Vector3(center.x + hx, center.y - hy, 0f);

        Debug.DrawLine(lb, lt, Color.green, 2f);
        Debug.DrawLine(lt, rt, Color.green, 2f);
        Debug.DrawLine(rt, rb, Color.green, 2f);
        Debug.DrawLine(rb, lb, Color.green, 2f);

        Collider2D[] colliders = Physics2D.OverlapBoxAll(center, new Vector2(rectW, rectH), 0f);

        for (int i = 0; i < colliders.Length; i++)
        {
            RoleObject target = colliders[i].GetComponentInParent<RoleObject>();
            if (target == null || target == role) continue;

            // 死了、无敌（替身）都不吃伤害
            if (!target.IsAlive || target.IsInvincible) continue;

            // 倒地的人能不能被打：0 = 能扫地，1 = 不能
            if (target.State == RoleState.KnockedDown && characterDmg.f_sweep != 0) continue;

            // 高度差太大不算命中
            if (Mathf.Abs(target.transform.position.y - role.transform.position.y) > characterDmg.f_distance) continue;

            if (characterDmg.f_HitTime != 0f)
            {
                if (target.State == RoleState.KnockedUp)
                    target.OnKnockUp(characterDmg, role);
                else
                    target.OnHit(characterDmg, role);
            }
            else
            {
                target.OnKnockUp(characterDmg, role);
            }

            role.GainChakraOnHit();
        }
    }
}