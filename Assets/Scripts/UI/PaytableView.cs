using System.Collections.Generic;
using System.Linq;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>Builds the paytable from the config at runtime, so it always matches the real payouts.</summary>
    public sealed class PaytableView : MonoBehaviour
    {
        [SerializeField] private PaytableRow rowPrefab;
        [SerializeField] private RectTransform rowContainer;

        public void Populate(IReadOnlyList<SymbolDefinition> symbols, int reelCount)
        {
            for (int i = rowContainer.childCount - 1; i >= 0; i--) Destroy(rowContainer.GetChild(i).gameObject);

            foreach (SymbolDefinition symbol in symbols.OrderByDescending(s => s.PayoutMultiplier))
            {
                PaytableRow row = Instantiate(rowPrefab, rowContainer);
                row.name = $"Row_{symbol.DisplayName}";
                row.Bind(symbol, reelCount);
            }
        }
    }
}
