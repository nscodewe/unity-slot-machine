using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Holds HUD readouts and interactive control buttons for the slot machine scene.
    /// </summary>
    public sealed class SlotHudView : MonoBehaviour
    {
        [Header("Readouts")]
        [SerializeField] private TMP_Text _creditsValueText;
        [SerializeField] private TMP_Text _betValueText;
        [SerializeField] private TMP_Text _winValueText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Image _paylineHighlight;

        [Header("Controls")]
        [SerializeField] private Button _spinButton;
        [SerializeField] private Button _betDecreaseButton;
        [SerializeField] private Button _betIncreaseButton;
        [SerializeField] private Button _paytableButton;
        [SerializeField] private Button _resetCreditsButton;
        [SerializeField] private Button _autoSpinButton;
        [SerializeField] private TMP_Text _autoSpinLabel;
        [SerializeField] private Button _muteButton;
        [SerializeField] private TMP_Text _muteLabel;

        public TMP_Text CreditsValueText => _creditsValueText;
        public TMP_Text BetValueText => _betValueText;
        public TMP_Text WinValueText => _winValueText;
        public TMP_Text StatusText => _statusText;
        public Image PaylineHighlight => _paylineHighlight;
        public Button SpinButton => _spinButton;
        public Button BetDecreaseButton => _betDecreaseButton;
        public Button BetIncreaseButton => _betIncreaseButton;
        public Button PaytableButton => _paytableButton;
        public Button ResetCreditsButton => _resetCreditsButton;
        public Button AutoSpinButton => _autoSpinButton;
        public Button MuteButton => _muteButton;

        public void ConfigureReferences(
            TMP_Text creditsValueText,
            TMP_Text betValueText,
            TMP_Text winValueText,
            TMP_Text statusText,
            Image paylineHighlight,
            Button spinButton,
            Button betDecreaseButton,
            Button betIncreaseButton,
            Button paytableButton,
            Button resetCreditsButton,
            Button autoSpinButton = null,
            TMP_Text autoSpinLabel = null,
            Button muteButton = null,
            TMP_Text muteLabel = null)
        {
            _creditsValueText = creditsValueText;
            _betValueText = betValueText;
            _winValueText = winValueText;
            _statusText = statusText;
            _paylineHighlight = paylineHighlight;
            _spinButton = spinButton;
            _betDecreaseButton = betDecreaseButton;
            _betIncreaseButton = betIncreaseButton;
            _paytableButton = paytableButton;
            _resetCreditsButton = resetCreditsButton;
            _autoSpinButton = autoSpinButton;
            _autoSpinLabel = autoSpinLabel;
            _muteButton = muteButton;
            _muteLabel = muteLabel;
        }

        public void SetAutoSpinState(bool enabled)
        {
            if (_autoSpinLabel != null)
            {
                _autoSpinLabel.text = enabled ? "AUTO: ON" : "AUTO: OFF";
            }
        }

        public void SetMuteState(bool muted)
        {
            if (_muteLabel != null)
            {
                _muteLabel.text = muted ? "SOUND: OFF" : "SOUND: ON";
            }
        }

        public void SetWinScale(float uniformScale)
        {
            if (_winValueText != null)
            {
                _winValueText.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }
        }

        public void SetCredits(int credits)
        {
            if (_creditsValueText != null)
            {
                _creditsValueText.text = credits.ToString("N0");
            }
        }

        public void SetBet(int bet)
        {
            if (_betValueText != null)
            {
                _betValueText.text = bet.ToString("N0");
            }
        }

        public void SetWin(int winAmount)
        {
            if (_winValueText != null)
            {
                _winValueText.text = winAmount.ToString("N0");
            }
        }

        public void SetStatus(string statusMessage)
        {
            if (_statusText != null)
            {
                _statusText.text = statusMessage ?? string.Empty;
            }
        }

        public void SetControlsInteractable(
            bool canSpin,
            bool canDecreaseBet,
            bool canIncreaseBet,
            bool canOpenModals,
            bool canResetCredits)
        {
            if (_spinButton != null)
            {
                _spinButton.interactable = canSpin;
            }

            if (_betDecreaseButton != null)
            {
                _betDecreaseButton.interactable = canDecreaseBet;
            }

            if (_betIncreaseButton != null)
            {
                _betIncreaseButton.interactable = canIncreaseBet;
            }

            if (_paytableButton != null)
            {
                _paytableButton.interactable = canOpenModals;
            }

            if (_resetCreditsButton != null)
            {
                _resetCreditsButton.interactable = canResetCredits;
            }
        }

        public void SetPaylineHighlight(Color color)
        {
            if (_paylineHighlight != null)
            {
                _paylineHighlight.color = color;
            }
        }
    }
}
