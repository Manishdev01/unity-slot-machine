using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>One paytable line: three symbol icons, the multiplier and any bonus.</summary>
    public sealed class PaytableRow : MonoBehaviour
    {
        [SerializeField] private Image[] icons;
        [SerializeField] private Text payoutText;
        [SerializeField] private Text bonusText;

        public void Bind(SymbolDefinition symbol, int reelCount)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].sprite = symbol.Sprite;
                icons[i].preserveAspect = true;
                icons[i].gameObject.SetActive(i < reelCount);
            }

            payoutText.text = $"x{symbol.PayoutMultiplier}";
            switch (symbol.Bonus)
            {
                case SymbolBonus.FreeSpins:
                    bonusText.text = $"+{symbol.FreeSpinsAwarded} FREE SPINS";
                    break;
                case SymbolBonus.Jackpot:
                    bonusText.text = "+ JACKPOT";
                    break;
                default:
                    bonusText.text = string.Empty;
                    break;
            }
        }
    }
}
