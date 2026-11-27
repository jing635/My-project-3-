using UnityEngine;

public class SkillStateLock : StateMachineBehaviour
{
    public static bool IsPlatyingSkill = false;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        IsPlatyingSkill = true;
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        IsPlatyingSkill = false;
    }
}