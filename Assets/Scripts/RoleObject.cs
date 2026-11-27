using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoleObject : MonoBehaviour
{
    //角色移动方向
    protected Vector2 moveDir = Vector2.zero;
    public int speed = 10;
    protected float nextAttackFaceDir = 1f;
    protected SpriteRenderer roleRenderer;
    protected Animator roleAnimator;


    protected virtual void Awake()
    {
        roleRenderer = this.transform.Find("Character").GetComponent<SpriteRenderer>();
        roleAnimator = this.transform.Find("Character").GetComponent<Animator>();
    }

    protected virtual void Update()
    {   
        bool IsFree = roleAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle") || roleAnimator.GetCurrentAnimatorStateInfo(0).IsName("Run");

        //技能
        if(SkillStateLock.IsPlatyingSkill)
            roleAnimator.SetBool("IsPlayingSkill", true);
        else
            roleAnimator.SetBool("IsPlayingSkill", false);

        //位移
        if(IsFree)
        {
            this.transform.Translate(moveDir.normalized * speed * Time.deltaTime);
            if(moveDir.x > 0)
            {
                roleRenderer.flipX = false;
            }
            else if(moveDir.x < 0)
            {
                roleRenderer.flipX = true;
            }

            if(moveDir == Vector2.zero)
            {
                ChangeAction(E_Action_Type.Idle);
            }
            else
            {
                ChangeAction(E_Action_Type.Move);
            }

        }
        else
        {
            if(Input.GetAxisRaw("Horizontal") > 0)
            {
                nextAttackFaceDir = 1f;
            }
            else if(Input.GetAxisRaw("Horizontal") > 0)
            {
                nextAttackFaceDir = -1f;
            }
        }
    }

    protected void SetFacingDir(bool isRight)
    {
        if(roleRenderer != null)
            roleRenderer.flipX = !isRight;
    }


    protected void ChangeAction(E_Action_Type actionType)
    {
        switch (actionType)
        {
            case E_Action_Type.Idle:
                roleAnimator.SetBool("IsMove", false);
                break;
            case E_Action_Type.Move:
                roleAnimator.SetBool("IsMove", true);
                break;
            case E_Action_Type.A1:
                break;
            case E_Action_Type.A2:
                break;
            case E_Action_Type.A3:
                break;
            case E_Action_Type.Skill1:
                break;
            case E_Action_Type.Skill2:
                break;
            case E_Action_Type.Skill3:
                break;
            case E_Action_Type.BeAttatacked:
                break;
            case E_Action_Type.KnockedUp:
                break;
            case E_Action_Type.Falling:
                break;
            case E_Action_Type.KnockedDown:
                break;
        }
    }
}

public enum E_Action_Type
{
    /// <summary>
    /// 待机
    /// </summary>
    Idle,
    /// <summary>
    /// 移动
    /// </summary>
    Move,
    /// <summary>
    /// A1
    /// </summary>
    A1,
    /// <summary>
    /// A2
    /// </summary>
    A2,
    /// <summary>
    /// A3
    /// </summary>
    A3,
    /// <summary>
    /// 一技能
    /// </summary>
    Skill1,
    /// <summary>
    /// 二技能
    /// </summary>
    Skill2,
    /// <summary>
    /// 三技能
    /// </summary>
    Skill3,
    /// <summary>
    /// 被攻击
    /// </summary>
    BeAttatacked,
    /// <summary>
    /// 击飞
    /// </summary>
    KnockedUp,
    /// <summary>
    /// 下落
    /// </summary>
    Falling,
    /// <summary>
    /// 倒地
    /// </summary>
    KnockedDown

}
