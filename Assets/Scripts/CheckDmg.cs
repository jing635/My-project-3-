using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 范围检测。挂在和 Animator 同一个物体（Character 子物体）上。
/// 在动画片段里加事件：函数选 Check，Float 参数填 dmg 表里的 f_id（1.1、2.1、4.2 …）。
/// 一个招式多个判定就加多个事件，参数各填各的。
/// </summary>
public class CheckDmg : MonoBehaviour
{
    [Header("归属（不填自动往父物体找）")]
    public RoleObject role;


    private void Awake()
    {
        if (role == null) role = GetComponentInParent<RoleObject>();
    }

    /// <summary>动画事件入口：dmgId = 伤害表 f_id</summary>
    public void Check(float dmgId)
    {
        if (role == null)
        {
            Debug.LogError("[CheckDmg] 没有 RoleObject");
            return;
        }
        string dmgName = role.roleId + "." + dmgId.ToString();

        CharacterDmg characterDmg = BattleInfo.dmgTable.dataDic[dmgName];
        
        if (characterDmg == null)
        {
            Debug.LogWarning("[CheckDmg] 伤害表里没有 f_id=" + dmgId);
            return;
        }

        string[] strs = characterDmg.f_Check_Range.Split(",");

        float offserX = float.Parse(strs[0]);
        float offserY = float.Parse(strs[1]);
        float rectW = float.Parse(strs[2]);
        float rectH = float.Parse(strs[3]);

        Collider2D[] colliders = Physics2D.OverlapBoxAll(new Vector2(role.Facing == 1f ? offserX : -offserX, role.Facing == 1f ? offserY : -offserY) + (Vector2)role.transform.position, 
                                            new Vector2(rectW, rectH), 0f);

        for(int i = 0; i < colliders.Length; i++)
        {
            RoleObject target = colliders[i].GetComponentInParent<RoleObject>();
            if (target != null && target != role)
            {
                if(Mathf.Abs(target.transform.position.y - role.transform.position.y) > characterDmg.f_distance)
                {
                    return;
                }
                if(characterDmg.f_HitTime != 0f)
                {
                    if (target.State == RoleState.KnockedUp)
                    {
                        target.OnKnockUp(characterDmg);
                        return;
                    }
                    target.OnHit(characterDmg);
                }
                else
                {
                    target.OnKnockUp(characterDmg);
                }
            }
        }
    }
   
}