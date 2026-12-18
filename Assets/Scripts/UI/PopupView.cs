using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>Modal Yes/No dialog (out of credits, exit...). The open "pop" is an Animator clip on the panel.</summary>
    public sealed class PopupView : MonoBehaviour
    {
        private static readonly int OpenTrigger = Animator.StringToHash("Open");

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Animator panelAnimator;
        [SerializeField] private Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action onYes;
        private Action onNo;

        public bool IsOpen { get; private set; }

        /// <summary>Raised when any popup button is pressed (for click sounds).</summary>
        public event Action ButtonPressed;

        private void Awake()
        {
            yesButton.onClick.AddListener(() => Close(true));
            noButton.onClick.AddListener(() => Close(false));
            SetVisible(false);
        }

        /// <param name="showNo">False shows a single confirmation (YES) button.</param>
        public void Show(string message, Action yes, Action no = null, bool showNo = true)
        {
            messageText.text = message;
            onYes = yes;
            onNo = no;
            noButton.gameObject.SetActive(showNo);
            SetVisible(true);
            if (panelAnimator != null && panelAnimator.runtimeAnimatorController != null) panelAnimator.SetTrigger(OpenTrigger);
        }

        private void Close(bool accepted)
        {
            Action callback = accepted ? onYes : onNo;
            onYes = null;
            onNo = null;
            SetVisible(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            ButtonPressed?.Invoke();
            callback?.Invoke();
        }

        private void SetVisible(bool visible)
        {
            IsOpen = visible;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.blocksRaycasts = visible;
            canvasGroup.interactable = visible;
        }
    }
}
