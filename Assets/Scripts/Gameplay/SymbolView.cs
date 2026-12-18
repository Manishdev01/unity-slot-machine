using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>One symbol cell on a reel strip. Handles its sprite, motion-blur stretch and win pulse.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class SymbolView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private float winPulseScale = 1.15f;
        [SerializeField] private float winPulseSpeed = 7f;

        [Tooltip("How much the symbol stretches vertically at full reel speed (fake motion blur).")]
        [SerializeField] private float blurStretch = 0.22f;

        private RectTransform rect;
        private Coroutine pulseRoutine;

        public SymbolDefinition Symbol { get; private set; }
        public RectTransform Rect => rect != null ? rect : (rect = (RectTransform)transform);

        private void Awake()
        {
            if (image == null) image = GetComponent<Image>();
        }

        public void SetSymbol(SymbolDefinition symbol)
        {
            if (image == null) image = GetComponent<Image>();
            Symbol = symbol;
            image.sprite = symbol != null ? symbol.Sprite : null;
            image.enabled = symbol != null;
        }

        /// <param name="amount">0 = still, 1 = full speed.</param>
        public void SetMotionBlur(float amount)
        {
            amount = Mathf.Clamp01(amount);
            Rect.localScale = new Vector3(1f - 0.06f * amount, 1f + blurStretch * amount, 1f);
            Color c = image.color;
            c.a = 1f - 0.3f * amount;
            image.color = c;
        }

        public void PlayWinPulse()
        {
            StopWinPulse();
            pulseRoutine = StartCoroutine(PulseRoutine());
        }

        public void StopWinPulse()
        {
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
                pulseRoutine = null;
            }
            Rect.localScale = Vector3.one;
        }

        private IEnumerator PulseRoutine()
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime * winPulseSpeed;
                float s = 1f + (winPulseScale - 1f) * (0.5f - 0.5f * Mathf.Cos(t));
                Rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }
    }
}
