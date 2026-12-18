using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>Displays credits, bet, last win, progressive jackpot, free spins and a status line.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text jackpotText;
        [SerializeField] private Text freeSpinsText;
        [SerializeField] private Text statusText;
        [SerializeField] private float countUpDuration = 0.9f;

        private int shownCredits;
        private Coroutine creditsRoutine;
        private Coroutine winRoutine;

        public float CountUpDuration => countUpDuration;

        public void SetCredits(int value, bool animate)
        {
            if (creditsRoutine != null) StopCoroutine(creditsRoutine);
            creditsRoutine = null;
            if (animate && isActiveAndEnabled && value > shownCredits)
            {
                creditsRoutine = StartCoroutine(CountUp(shownCredits, value, v =>
                {
                    shownCredits = v;
                    creditsText.text = NumberFormat.Credits(v);
                }));
            }
            else
            {
                shownCredits = value;
                creditsText.text = NumberFormat.Credits(value);
            }
        }

        public void SetWin(int value, bool animate)
        {
            if (winRoutine != null) StopCoroutine(winRoutine);
            winRoutine = null;
            if (animate && isActiveAndEnabled && value > 0)
            {
                winRoutine = StartCoroutine(CountUp(0, value, v => winText.text = NumberFormat.Credits(v)));
            }
            else
            {
                winText.text = NumberFormat.Credits(value);
            }
        }

        public void SetBet(int value) => betText.text = NumberFormat.Credits(value);

        public void SetJackpot(int value) => jackpotText.text = NumberFormat.Credits(value);

        public void SetFreeSpins(int count)
        {
            freeSpinsText.gameObject.SetActive(count > 0);
            freeSpinsText.text = $"FREE SPINS: {count}";
        }

        public void SetStatus(string message) => statusText.text = message;

        private IEnumerator CountUp(int from, int to, System.Action<int> apply)
        {
            float t = 0f;
            while (t < countUpDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / countUpDuration);
                float eased = 1f - (1f - p) * (1f - p);
                apply(Mathf.RoundToInt(Mathf.Lerp(from, to, eased)));
                yield return null;
            }
            apply(to);
        }
    }
}
