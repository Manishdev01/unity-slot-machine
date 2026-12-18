using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>The machine's pull lever. Clicking it spins; the pull itself is an Animator clip (sprite swap).</summary>
    public sealed class LeverView : MonoBehaviour
    {
        private static readonly int PullTrigger = Animator.StringToHash("Pull");

        [SerializeField] private Animator animator;
        [Tooltip("Invisible button covering the lever so only the lever itself is clickable.")]
        [SerializeField] private Button hitArea;

        public event Action Pulled;

        private void Awake()
        {
            if (hitArea != null) hitArea.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (hitArea != null) hitArea.onClick.RemoveListener(HandleClick);
        }

        public void PlayPull()
        {
            if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger(PullTrigger);
        }

        public void SetInteractable(bool interactable)
        {
            if (hitArea != null) hitArea.interactable = interactable;
        }

        private void HandleClick() => Pulled?.Invoke();
    }
}
