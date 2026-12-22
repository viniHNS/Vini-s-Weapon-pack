using Comfort.Common;
using EFT;
using UnityEngine;

namespace viniHNS.viniWW2Collection
{
    // EFT holds the bolt forward via the PPSh Hammer layer while Armed is false.
    // Leave Armed and ammunition to EFT. During the MP40 empty reload only,
    // let the Hands clips drive the bolt until the normal Arm event takes over.
    internal sealed class Mp40Reload
    {
        private const string Template = "2024b599dc5f3e4d090da684";
        private static readonly int Start = Animator.StringToHash("MP40 EMPTY START");
        private static readonly int Remove = Animator.StringToHash("MP40 EMPTY OUT");
        private static readonly int Insert = Animator.StringToHash("MP40 EMPTY IN");
        private static readonly int Finish = Animator.StringToHash("MP40 EMPTY FINISH");
        private static readonly int Inventory = Animator.StringToHash("RELOAD CHARGE END");
        private FirearmsAnimator controlled;
        private float previous;

        public void Tick()
        {
            var player = Singleton<GameWorld>.Instance?.MainPlayer;
            var hands = player?.HandsController as Player.FirearmController;
            var weapon = hands?.Item;
            var fa = weapon != null && (string)weapon.TemplateId == Template ? hands.FirearmsAnimator : null;
            if (controlled != fa) controlled = null;
            if (fa == null || fa.HAMMER_LAYER_INDEX < 0) return;
            var animator = fa.Animator;
            if (animator == null) return;
            var state = animator.GetCurrentAnimatorStateInfo(1).shortNameHash;
            if (!weapon.Armed && (state == Start || state == Remove || state == Insert ||
                (controlled != null && (state == Finish || state == Inventory))))
            {
                if (controlled == null)
                {
                    previous = animator.GetLayerWeight(fa.HAMMER_LAYER_INDEX);
                    controlled = fa;
                }
                animator.SetLayerWeight(fa.HAMMER_LAYER_INDEX, 0f);
            }
            else if (controlled != null)
            {
                // On cancellation without an Arm event, restore the original disarmed pose.
                if (!weapon.Armed) animator.SetLayerWeight(fa.HAMMER_LAYER_INDEX, previous);
                controlled = null;
            }
        }
    }
}

