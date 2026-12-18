using System;
using System.Collections;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Orchestrates player input, RNG spin execution, HUD state, and modal dialogs
    /// by bridging <see cref="SlotGameSession"/> with <see cref="SlotMachineViewRoot"/>.
    /// </summary>
    public sealed class SlotMachineController : MonoBehaviour
    {
        private enum PendingConfirmAction
        {
            None = 0,
            RefillCredits = 1,
            ResetCredits = 2
        }

        [SerializeField] private SlotMachineViewRoot _viewRoot;

        private SlotGameSession _session;
        private PendingConfirmAction _pendingConfirmAction;
        private Coroutine _spinSequenceCoroutine;
        private bool _autoSpinEnabled;
        private float _nextAutoSpinTime;

        public SlotGameSession Session => _session;
        public SlotMachineViewRoot ViewRoot => _viewRoot;

        public void ConfigureReferences(SlotMachineViewRoot viewRoot)
        {
            _viewRoot = viewRoot;
        }

        private void Awake()
        {
            if (_viewRoot == null)
            {
                _viewRoot = GetComponent<SlotMachineViewRoot>();
            }

            InitializeSession(new SystemRandomProvider());
            BindUiEvents();
            RefreshAllViews();
        }

        private void OnDestroy()
        {
            UnbindUiEvents();
        }

        private void Update()
        {
            if (_session == null || _viewRoot == null)
            {
                return;
            }

            if (_viewRoot.PopupDialogView != null && _viewRoot.PopupDialogView.IsAnyModalOpen)
            {
                return;
            }

            if (SlotInputHelper.WasSpinShortcutPressedThisFrame())
            {
                HandleSpinRequested();
                return;
            }

            if (_autoSpinEnabled && _session.State == SlotGameState.Idle && Time.unscaledTime >= _nextAutoSpinTime)
            {
                if (_session.Wallet.CanAffordCurrentBet)
                {
                    HandleSpinRequested();
                }
                else
                {
                    SetAutoSpin(false);
                }
            }
        }

        /// <summary>
        /// Allows automated tests to inject a deterministic <see cref="IRandomProvider"/>.
        /// </summary>
        public void InitializeSession(IRandomProvider randomProvider)
        {
            if (_viewRoot == null || _viewRoot.Config == null)
            {
                return;
            }

            if (_spinSequenceCoroutine != null)
            {
                StopCoroutine(_spinSequenceCoroutine);
                _spinSequenceCoroutine = null;
            }

            _session = SlotGameSession.FromConfig(_viewRoot.Config, randomProvider ?? new SystemRandomProvider());
            _pendingConfirmAction = PendingConfirmAction.None;
            _autoSpinEnabled = false;
            RefreshAllViews();
        }

        public void HandleSpinRequested()
        {
            if (_session == null || _viewRoot == null)
            {
                return;
            }

            if (_viewRoot.PopupDialogView != null && _viewRoot.PopupDialogView.IsAnyModalOpen)
            {
                return;
            }

            if (_session.State != SlotGameState.Idle)
            {
                return;
            }

            if (!_session.Wallet.CanAffordCurrentBet)
            {
                if (_session.NeedsRefill)
                {
                    OpenRefillPrompt();
                }
                else
                {
                    _viewRoot.HudView?.SetStatus("LOWER BET OR RESET CREDITS");
                }

                return;
            }

            if (!_session.TryBeginSpin(out SpinOutcome outcome))
            {
                return;
            }

            // Update credits immediately on bet deduction and lock controls.
            RefreshHudState();
            _viewRoot.HudView?.SetWin(0);
            _viewRoot.HudView?.SetStatus("SPINNING...");
            _viewRoot.SoundBank?.PlaySpinStart();

            _spinSequenceCoroutine = StartCoroutine(RunSpinSequenceCoroutine(outcome));
        }

        private IEnumerator RunSpinSequenceCoroutine(SpinOutcome outcome)
        {
            _viewRoot.LeverView?.PlayPullAnimation();

            float baseDuration = _viewRoot.Config.BaseSpinDurationSeconds;
            float stagger = _viewRoot.Config.ReelStopStaggerSeconds;
            float speed = _viewRoot.Config.SpinSpeedSymbolsPerSecond;

            int remainingReels = _viewRoot.Reels.Length;
            for (int i = 0; i < _viewRoot.Reels.Length; i++)
            {
                int reelIndex = i;
                ReelView reel = _viewRoot.Reels[reelIndex];
                if (reel != null)
                {
                    float duration = baseDuration + (reelIndex * stagger);
                    StartCoroutine(RunSingleReelCoroutine(
                        reelIndex,
                        reel,
                        _session.ReelStrips[reelIndex],
                        outcome.StopIndices[reelIndex],
                        duration,
                        speed,
                        () => remainingReels--));
                }
                else
                {
                    remainingReels--;
                }
            }

            while (remainingReels > 0)
            {
                yield return null;
            }

            WinResult result = _session.CompleteSpinAnimation();
            if (result.IsWin)
            {
                _viewRoot.SoundBank?.PlayWinJingle(result.MatchedSymbol == SymbolId.Seven);
                yield return StartCoroutine(PresentWinCoroutine(result));
                _session.FinishWinPresentation();
            }
            else
            {
                _viewRoot.HudView?.SetStatus(_session.NeedsRefill ? "OUT OF CREDITS" : "NO WIN — TRY AGAIN");
            }

            RefreshHudState();

            if (_session.NeedsRefill)
            {
                SetAutoSpin(false);
                OpenRefillPrompt();
            }
            else if (_autoSpinEnabled)
            {
                _nextAutoSpinTime = Time.unscaledTime + 0.45f;
            }

            _spinSequenceCoroutine = null;
        }

        private IEnumerator RunSingleReelCoroutine(
            int reelIndex,
            ReelView reel,
            ReelStrip strip,
            int stopIndex,
            float duration,
            float speed,
            Action onCompleted)
        {
            yield return StartCoroutine(reel.SpinToStopCoroutine(strip, stopIndex, ResolveSymbolSprite, duration, speed));
            _viewRoot.SoundBank?.PlayReelStop(reelIndex);
            onCompleted?.Invoke();
        }

        private IEnumerator PresentWinCoroutine(WinResult result)
        {
            string symbolName = GetSymbolDisplayName(result.MatchedSymbol);
            string prefix = result.MatchedSymbol == SymbolId.Seven ? "JACKPOT!" : "WIN!";
            _viewRoot.HudView?.SetStatus($"{prefix} 3x {symbolName} (+{result.Payout:N0})");
            RefreshHudState();

            const float presentationSeconds = 0.75f;
            float elapsed = 0f;

            while (elapsed < presentationSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / presentationSeconds);

                int displayedWin = Mathf.RoundToInt(Mathf.Lerp(0f, result.Payout, t));
                _viewRoot.HudView?.SetWin(displayedWin);

                // Pulse payline highlight, win counter, and center symbol cells cleanly.
                float pulse = Mathf.Sin(t * Mathf.PI * 3f) * 0.5f + 0.5f;
                _viewRoot.HudView?.SetPaylineHighlight(new Color(1f, 0.84f, 0.25f, Mathf.Lerp(0.14f, 0.44f, pulse)));
                _viewRoot.HudView?.SetWinScale(1f + (0.12f * Mathf.Sin(t * Mathf.PI * 2f)));

                float cellScale = 1f + (0.12f * Mathf.Sin(t * Mathf.PI * 3f));
                SetAllCenterCellScale(cellScale);

                yield return null;
            }

            _viewRoot.HudView?.SetWin(result.Payout);
            _viewRoot.HudView?.SetWinScale(1f);
            _viewRoot.HudView?.SetPaylineHighlight(new Color(1f, 0.84f, 0.25f, 0.08f));
            SetAllCenterCellScale(1f);
        }

        private void SetAllCenterCellScale(float scale)
        {
            if (_viewRoot == null || _viewRoot.Reels == null)
            {
                return;
            }

            for (int i = 0; i < _viewRoot.Reels.Length; i++)
            {
                _viewRoot.Reels[i]?.SetCenterCellScale(scale);
            }
        }

        public void HandleBetDelta(int delta)
        {
            if (_session == null || _session.State != SlotGameState.Idle)
            {
                return;
            }

            if (_session.TryAdjustBet(delta))
            {
                _viewRoot.SoundBank?.PlayBetClick();
                RefreshHudState();
                _viewRoot.HudView?.SetStatus($"BET SET TO {_session.Wallet.CurrentBet:N0}");
            }
        }

        public void OpenPaytableModal()
        {
            if (_session == null || _session.State != SlotGameState.Idle)
            {
                return;
            }

            _pendingConfirmAction = PendingConfirmAction.None;
            _viewRoot.PopupDialogView?.ShowPaytable();
        }

        public void OpenResetCreditsPrompt()
        {
            if (_session == null || _session.State != SlotGameState.Idle)
            {
                return;
            }

            _pendingConfirmAction = PendingConfirmAction.ResetCredits;
            _viewRoot.PopupDialogView?.ShowConfirm(
                "RESET VIRTUAL CREDITS",
                $"Reset virtual credits to {_viewRoot.Config.StartingCredits:N0}?");
        }

        public void OpenRefillPrompt()
        {
            if (_session == null || _viewRoot == null)
            {
                return;
            }

            _pendingConfirmAction = PendingConfirmAction.RefillCredits;
            _viewRoot.PopupDialogView?.ShowConfirm(
                "REFILL VIRTUAL CREDITS",
                $"Out of virtual credits! Add {_viewRoot.Config.FreeRefillAmount:N0} free virtual credits to keep playing?");
        }

        private void HandleConfirmYes()
        {
            if (_session == null || _viewRoot == null)
            {
                return;
            }

            PendingConfirmAction action = _pendingConfirmAction;
            _pendingConfirmAction = PendingConfirmAction.None;
            _viewRoot.PopupDialogView?.HideAll();

            if (action == PendingConfirmAction.RefillCredits)
            {
                if (_session.TryGrantFreeRefill())
                {
                    _viewRoot.HudView?.SetStatus($"ADDED {_viewRoot.Config.FreeRefillAmount:N0} FREE CREDITS");
                }
            }
            else if (action == PendingConfirmAction.ResetCredits)
            {
                if (_session.TryResetCredits(_viewRoot.Config.StartingCredits))
                {
                    _viewRoot.HudView?.SetWin(0);
                    _viewRoot.HudView?.SetStatus("CREDITS RESET — READY TO SPIN");
                }
            }

            RefreshHudState();
        }

        private void HandleConfirmNo()
        {
            _pendingConfirmAction = PendingConfirmAction.None;
            _viewRoot?.PopupDialogView?.HideAll();
            RefreshHudState();
        }

        private void HandlePaytableClose()
        {
            _viewRoot?.PopupDialogView?.HideAll();
            RefreshHudState();
        }

        private void RefreshAllViews()
        {
            RefreshHudState();
            _viewRoot?.HudView?.SetWin(0);
            _viewRoot?.HudView?.SetStatus("READY TO SPIN");
            _viewRoot?.HudView?.SetAutoSpinState(_autoSpinEnabled);
            _viewRoot?.HudView?.SetMuteState(_viewRoot.SoundBank != null && _viewRoot.SoundBank.IsMuted);
            _viewRoot?.PopupDialogView?.HideAll();
            _viewRoot?.LeverView?.SetPulled(false);
        }

        private void ToggleAutoSpin()
        {
            SetAutoSpin(!_autoSpinEnabled);
        }

        private void SetAutoSpin(bool enabled)
        {
            _autoSpinEnabled = enabled;
            _nextAutoSpinTime = Time.unscaledTime + 0.1f;
            _viewRoot?.HudView?.SetAutoSpinState(_autoSpinEnabled);
        }

        private void ToggleMute()
        {
            if (_viewRoot?.SoundBank == null)
            {
                return;
            }

            bool muted = _viewRoot.SoundBank.ToggleMute();
            _viewRoot.HudView?.SetMuteState(muted);
        }

        private void RefreshHudState()
        {
            if (_session == null || _viewRoot == null || _viewRoot.HudView == null)
            {
                return;
            }

            SlotWallet wallet = _session.Wallet;
            _viewRoot.HudView.SetCredits(wallet.Credits);
            _viewRoot.HudView.SetBet(wallet.CurrentBet);

            bool isIdle = _session.State == SlotGameState.Idle;
            bool canSpin = isIdle && (wallet.CanAffordCurrentBet || _session.NeedsRefill);
            bool canDecrease = isIdle && wallet.CurrentBetIndex > 0;
            bool canIncrease = isIdle && wallet.CurrentBetIndex < wallet.BetSteps.Count - 1;

            _viewRoot.HudView.SetControlsInteractable(
                canSpin: canSpin,
                canDecreaseBet: canDecrease,
                canIncreaseBet: canIncrease,
                canOpenModals: isIdle,
                canResetCredits: isIdle);

            if (_viewRoot.LeverView != null && _viewRoot.LeverView.LeverButton != null)
            {
                _viewRoot.LeverView.LeverButton.interactable = canSpin;
            }
        }

        private Sprite ResolveSymbolSprite(SymbolId symbolId)
        {
            if (_viewRoot != null && _viewRoot.Config != null &&
                _viewRoot.Config.TryGetSymbolDefinition(symbolId, out SymbolDefinition def))
            {
                return def.Sprite;
            }

            return null;
        }

        private string GetSymbolDisplayName(SymbolId symbolId)
        {
            if (_viewRoot != null && _viewRoot.Config != null &&
                _viewRoot.Config.TryGetSymbolDefinition(symbolId, out SymbolDefinition def))
            {
                return def.DisplayName;
            }

            return symbolId.ToString();
        }

        private void BindUiEvents()
        {
            if (_viewRoot == null)
            {
                return;
            }

            if (_viewRoot.HudView != null)
            {
                _viewRoot.HudView.SpinButton?.onClick.AddListener(HandleSpinRequested);
                _viewRoot.HudView.BetDecreaseButton?.onClick.AddListener(OnBetDecreaseClicked);
                _viewRoot.HudView.BetIncreaseButton?.onClick.AddListener(OnBetIncreaseClicked);
                _viewRoot.HudView.PaytableButton?.onClick.AddListener(OpenPaytableModal);
                _viewRoot.HudView.ResetCreditsButton?.onClick.AddListener(OpenResetCreditsPrompt);
                _viewRoot.HudView.AutoSpinButton?.onClick.AddListener(ToggleAutoSpin);
                _viewRoot.HudView.MuteButton?.onClick.AddListener(ToggleMute);
            }

            if (_viewRoot.LeverView != null && _viewRoot.LeverView.LeverButton != null)
            {
                _viewRoot.LeverView.LeverButton.onClick.AddListener(HandleSpinRequested);
            }

            if (_viewRoot.PopupDialogView != null)
            {
                _viewRoot.PopupDialogView.PaytableCloseButton?.onClick.AddListener(HandlePaytableClose);
                _viewRoot.PopupDialogView.YesButton?.onClick.AddListener(HandleConfirmYes);
                _viewRoot.PopupDialogView.NoButton?.onClick.AddListener(HandleConfirmNo);
            }
        }

        private void UnbindUiEvents()
        {
            if (_viewRoot == null)
            {
                return;
            }

            if (_viewRoot.HudView != null)
            {
                _viewRoot.HudView.SpinButton?.onClick.RemoveListener(HandleSpinRequested);
                _viewRoot.HudView.BetDecreaseButton?.onClick.RemoveListener(OnBetDecreaseClicked);
                _viewRoot.HudView.BetIncreaseButton?.onClick.RemoveListener(OnBetIncreaseClicked);
                _viewRoot.HudView.PaytableButton?.onClick.RemoveListener(OpenPaytableModal);
                _viewRoot.HudView.ResetCreditsButton?.onClick.RemoveListener(OpenResetCreditsPrompt);
                _viewRoot.HudView.AutoSpinButton?.onClick.RemoveListener(ToggleAutoSpin);
                _viewRoot.HudView.MuteButton?.onClick.RemoveListener(ToggleMute);
            }

            if (_viewRoot.LeverView != null && _viewRoot.LeverView.LeverButton != null)
            {
                _viewRoot.LeverView.LeverButton.onClick.RemoveListener(HandleSpinRequested);
            }

            if (_viewRoot.PopupDialogView != null)
            {
                _viewRoot.PopupDialogView.PaytableCloseButton?.onClick.RemoveListener(HandlePaytableClose);
                _viewRoot.PopupDialogView.YesButton?.onClick.RemoveListener(HandleConfirmYes);
                _viewRoot.PopupDialogView.NoButton?.onClick.RemoveListener(HandleConfirmNo);
            }
        }

        private void OnBetDecreaseClicked() => HandleBetDelta(-1);
        private void OnBetIncreaseClicked() => HandleBetDelta(1);
    }
}
