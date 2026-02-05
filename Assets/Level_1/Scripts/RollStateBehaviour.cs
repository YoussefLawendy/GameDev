using UnityEngine;

namespace Level_1
{
    public class RollStateBehaviour : StateMachineBehaviour
    {
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // Automatically called when roll animation finishes
        PlayerMovementRigidbody player = animator.GetComponent<PlayerMovementRigidbody>();
        if (player != null)
        {
            player.EndRoll();
        }
    }
    }
}
