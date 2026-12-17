using System;
using System.Collections.Generic;
using SlotMachine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Visual container for one masked reel column and its pooled symbol cells.
    /// Motion and outcome alignment are driven in M4.
    /// </summary>
    public sealed class ReelView : MonoBehaviour
    {
        [SerializeField] private RectMask2D _viewportMask;
        [SerializeField] private RectTransform _symbolContainer;
        [SerializeField] private Image _glassOverlay;
        [SerializeField] private List<SymbolCellView> _cells = new List<SymbolCellView>();
        [SerializeField] private float _cellPitch = 136f;

        public RectMask2D ViewportMask => _viewportMask;
        public RectTransform SymbolContainer => _symbolContainer;
        public Image GlassOverlay => _glassOverlay;
        public IReadOnlyList<SymbolCellView> Cells => _cells;
        public float CellPitch => _cellPitch;

        public void ConfigureReferences(
            RectMask2D viewportMask,
            RectTransform symbolContainer,
            Image glassOverlay,
            List<SymbolCellView> cells,
            float cellPitch)
        {
            _viewportMask = viewportMask;
            _symbolContainer = symbolContainer;
            _glassOverlay = glassOverlay;
            _cells = cells ?? new List<SymbolCellView>();
            _cellPitch = Mathf.Max(1f, cellPitch);
        }

        public SymbolCellView CenterCell => _cells.Count >= 5 ? _cells[2] : (_cells.Count >= 3 ? _cells[1] : null);

        public void ShowOutcomeImmediate(ReelStrip strip, int stopIndex, Func<SymbolId, Sprite> spriteResolver)
        {
            if (strip == null || spriteResolver == null || _cells.Count < 3)
            {
                return;
            }

            if (_symbolContainer != null)
            {
                _symbolContainer.anchoredPosition = Vector2.zero;
            }

            // Bottom-to-top strip: index 2 is center (stopIndex), +1 is above, -1 is below.
            int centerIndex = _cells.Count >= 5 ? 2 : 1;
            for (int i = 0; i < _cells.Count; i++)
            {
                int offset = i - centerIndex;
                // Moving upward on screen (+offset) shows earlier/previous symbols on the downward-spinning strip.
                SymbolId symbol = strip.GetSymbolAt(stopIndex - offset);
                _cells[i].SetSprite(spriteResolver(symbol));
            }
        }

        public void SetStaticPreviewSprites(Sprite top, Sprite center, Sprite bottom)
        {
            if (_cells.Count < 3)
            {
                return;
            }

            // Cells are ordered bottom-to-top: index 1 = bottom (-pitch), index 2 = center (0), index 3 = top (+pitch).
            if (_cells.Count >= 5)
            {
                _cells[0].SetSprite(top);
                _cells[1].SetSprite(bottom);
                _cells[2].SetSprite(center);
                _cells[3].SetSprite(top);
                _cells[4].SetSprite(bottom);
            }
            else
            {
                _cells[0].SetSprite(bottom);
                _cells[1].SetSprite(center);
                _cells[2].SetSprite(top);
            }
        }
    }
}
