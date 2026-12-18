using System;
using System.Collections;
using System.Collections.Generic;
using SlotMachine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Visual container for one masked reel column and its pooled symbol cells,
    /// driving smooth wrap-around scrolling, deceleration, and overshoot settle.
    /// </summary>
    public sealed class ReelView : MonoBehaviour
    {
        [SerializeField] private RectMask2D _viewportMask;
        [SerializeField] private RectTransform _symbolContainer;
        [SerializeField] private Image _glassOverlay;
        [SerializeField] private List<SymbolCellView> _cells = new List<SymbolCellView>();
        [SerializeField] private float _cellPitch = 136f;

        private int _currentCenterIndex;

        public RectMask2D ViewportMask => _viewportMask;
        public RectTransform SymbolContainer => _symbolContainer;
        public Image GlassOverlay => _glassOverlay;
        public IReadOnlyList<SymbolCellView> Cells => _cells;
        public float CellPitch => _cellPitch;
        public bool IsSpinning { get; private set; }

        public SymbolCellView CenterCell => _cells.Count >= 5 ? _cells[2] : (_cells.Count >= 3 ? _cells[1] : null);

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

        public void SetCenterCellScale(float uniformScale)
        {
            SymbolCellView center = CenterCell;
            if (center != null)
            {
                center.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }
        }

        public void ShowOutcomeImmediate(ReelStrip strip, int stopIndex, Func<SymbolId, Sprite> spriteResolver)
        {
            if (strip == null || spriteResolver == null || _cells.Count < 3)
            {
                return;
            }

            _currentCenterIndex = ((stopIndex % strip.Length) + strip.Length) % strip.Length;
            if (_symbolContainer != null)
            {
                _symbolContainer.anchoredPosition = Vector2.zero;
            }

            ApplyStripSprites(strip, _currentCenterIndex, spriteResolver);
        }

        public IEnumerator SpinToStopCoroutine(
            ReelStrip strip,
            int targetStopIndex,
            Func<SymbolId, Sprite> spriteResolver,
            float spinDurationSeconds,
            float symbolsPerSecond)
        {
            if (strip == null || spriteResolver == null || _cells.Count < 3 || _symbolContainer == null)
            {
                ShowOutcomeImmediate(strip, targetStopIndex, spriteResolver);
                yield break;
            }

            IsSpinning = true;

            float maxSpeedPx = Mathf.Max(1f, symbolsPerSecond) * _cellPitch;
            float accelDuration = Mathf.Min(0.18f, spinDurationSeconds * 0.25f);
            float decelDuration = Mathf.Min(0.42f, spinDurationSeconds * 0.45f);
            float spinPhaseEnd = Mathf.Max(accelDuration, spinDurationSeconds - decelDuration);

            float elapsed = 0f;
            float localOffset = 0f;

            // Phase 1 & 2: Smooth acceleration to cruise speed, wrapping strip seamlessly downward.
            while (elapsed < spinPhaseEnd)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                float speedFactor = accelDuration > 0f ? Mathf.Clamp01(elapsed / accelDuration) : 1f;
                float easedFactor = speedFactor * speedFactor * (3f - 2f * speedFactor);
                localOffset += maxSpeedPx * easedFactor * dt;

                while (localOffset >= _cellPitch)
                {
                    localOffset -= _cellPitch;
                    _currentCenterIndex = (_currentCenterIndex - 1 + strip.Length) % strip.Length;
                    ApplyStripSprites(strip, _currentCenterIndex, spriteResolver);
                }

                _symbolContainer.anchoredPosition = new Vector2(0f, -localOffset);
                yield return null;
            }

            // Phase 3: Compute exact whole-cell distance to land on targetStopIndex after deceleration.
            int normalizedTarget = ((targetStopIndex % strip.Length) + strip.Length) % strip.Length;
            int stepsToTarget = (_currentCenterIndex - normalizedTarget + strip.Length) % strip.Length;
            int minDecelSteps = Mathf.Max(strip.Length, Mathf.RoundToInt(symbolsPerSecond * decelDuration * 0.5f));
            while (stepsToTarget < minDecelSteps)
            {
                stepsToTarget += strip.Length;
            }

            float totalDecelPixels = (stepsToTarget * _cellPitch) - localOffset;
            float startOffset = localOffset;
            int startCenter = _currentCenterIndex;
            float decelElapsed = 0f;
            float overshootAmplitude = _cellPitch * 0.11f;

            while (decelElapsed < decelDuration)
            {
                decelElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(decelElapsed / decelDuration);

                // Cubic ease-out for main travel + damped overshoot pulse near landing.
                float inv = 1f - t;
                float easedTravel = 1f - (inv * inv * inv);
                float bounce = Mathf.Sin(t * Mathf.PI) * (1f - t) * overshootAmplitude;
                float traveled = (totalDecelPixels * easedTravel) + bounce;

                float totalOffsetFromStart = startOffset + traveled;
                int steppedCells = Mathf.FloorToInt(totalOffsetFromStart / _cellPitch);
                float remainder = totalOffsetFromStart - (steppedCells * _cellPitch);

                int desiredCenter = ((startCenter - steppedCells) % strip.Length + strip.Length) % strip.Length;
                if (desiredCenter != _currentCenterIndex)
                {
                    _currentCenterIndex = desiredCenter;
                    ApplyStripSprites(strip, _currentCenterIndex, spriteResolver);
                }

                _symbolContainer.anchoredPosition = new Vector2(0f, -remainder);
                yield return null;
            }

            ShowOutcomeImmediate(strip, targetStopIndex, spriteResolver);
            IsSpinning = false;
        }

        private void ApplyStripSprites(ReelStrip strip, int centerIndex, Func<SymbolId, Sprite> spriteResolver)
        {
            int centerCellIndex = _cells.Count >= 5 ? 2 : 1;
            for (int i = 0; i < _cells.Count; i++)
            {
                int offset = i - centerCellIndex;
                SymbolId symbol = strip.GetSymbolAt(centerIndex - offset);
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
