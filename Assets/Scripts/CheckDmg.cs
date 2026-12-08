using UnityEngine;

public class CheckDmg : MonoBehaviour
{
    [Header("归属（不填自动往父物体找）")]
    public RoleObject role;

    private void Awake()
    {
        if (role == null) role = GetComponentInParent<RoleObject>();
    }

    public void Check(float dmgId)
    {
        if (role == null) { Debug.LogError("[CheckDmg] 没有 RoleObject"); return; }
        if (BattleInfo.dmgTable == null) { Debug.LogWarning("[CheckDmg] 伤害表没加载"); return; }

        string dmgName = role.roleId + "." +
            dmgId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        CharacterDmg characterDmg;
        if (!BattleInfo.dmgTable.dataDic.TryGetValue(dmgName, out characterDmg) || characterDmg == null)
        {
            Debug.LogWarning("[CheckDmg] 伤害表里没有 " + dmgName);
            return;
        }

        if (string.IsNullOrEmpty(characterDmg.f_Check_Range))
        {
            Debug.LogWarning("[CheckDmg] " + dmgName + " 没有范围数据");
            return;
        }

        string[] strs = characterDmg.f_Check_Range.Replace('，', ',').Split(',');
        if (strs.Length < 4)
        {
            Debug.LogWarning("[CheckDmg] 范围格式不对：" + characterDmg.f_Check_Range);
            return;
        }

        float offsetX = float.Parse(strs[0]);
        float offsetY = float.Parse(strs[1]);
        float rectW = float.Parse(strs[2]);
        float rectH = float.Parse(strs[3]);

        Vector2 center = new Vector2(role.Facing == 1f ? offsetX : -offsetX, offsetY)
                       + (Vector2)role.transform.position;

        Collider2D[] colliders = Physics2D.OverlapBoxAll(center, new Vector2(rectW, rectH), 0f);

        for (int i = 0; i < colliders.Length; i++)
        {
            RoleObject target = colliders[i].GetComponentInParent<RoleObject>();
            if (target == null || target == role) continue;

            // 死了、无敌（替身）都不吃伤害
            if (!target.IsAlive || target.IsInvincible) continue;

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
        }
    }
}