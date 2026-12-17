using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Displays one symbol tier and its three-of-a-kind payout multiplier in the paytable.
    /// </summary>
    public sealed class PaytableRowView : MonoBehaviour
    {
        [SerializeField] private Image _symbolIcon;
        [SerializeField] private TMP_Text _symbolNameText;
        [SerializeField] private TMP_Text _multiplierText;

        public Image SymbolIcon => _symbolIcon;
        public TMP_Text SymbolNameText => _symbolNameText;
        public TMP_Text MultiplierText => _multiplierText;

        public void ConfigureReferences(Image symbolIcon, TMP_Text symbolNameText, TMP_Text multiplierText)
        {
            _symbolIcon = symbolIcon;
            _symbolNameText = symbolNameText;
            _multiplierText = multiplierText;
        }

        public void Bind(Sprite icon, string label, int multiplier)
        {
            if (_symbolIcon != null)
            {
                _symbolIcon.sprite = icon;
                _symbolIcon.preserveAspect = true;
            }

            if (_symbolNameText != null)
            {
                _symbolNameText.text = label;
            }

            if (_multiplierText != null)
            {
                _multiplierText.text = $"3x = {multiplier}x BET";
            }
        }
    }
}
