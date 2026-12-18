using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>"WIN +500" banner over the machine. Pop-in and pulse are Animator clips (Hidden / Show / Pulse).</summary>
    public sealed class WinBanner : MonoBehaviour
    {
        private static readonly int ShowTrigger = Animator.StringToHash("Show");
        private static readonly int HideTrigger = Animator.StringToHash("Hide");

        [SerializeField] private Animator animator;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text messageText;

        private bool HasAnimator => animator != null && animator.runtimeAnimatorController != null;

        private void Awake()
        {
            if (!HasAnimator && canvasGroup != null) canvasGroup.alpha = 0f;
        }

        public void Show(string message)
        {
            messageText.text = message;
            if (HasAnimator)
            {
                animator.ResetTrigger(HideTrigger);
                animator.SetTrigger(ShowTrigger);
            }
            else if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        public void Hide()
        {
            if (HasAnimator)
            {
                animator.ResetTrigger(ShowTrigger);
                animator.SetTrigger(HideTrigger);
            }
            else if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }
    }
}
