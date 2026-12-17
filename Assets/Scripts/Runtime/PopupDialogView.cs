using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Controls the modal overlay panels for the Paytable and Yes/No credit confirmation dialogs.
    /// </summary>
    public sealed class PopupDialogView : MonoBehaviour
    {
        [SerializeField] private GameObject _modalBackdrop;
        [SerializeField] private GameObject _paytablePanel;
        [SerializeField] private GameObject _confirmPanel;
        [SerializeField] private Transform _paytableRowsParent;
        [SerializeField] private Button _paytableCloseButton;
        [SerializeField] private TMP_Text _confirmTitleText;
        [SerializeField] private TMP_Text _confirmMessageText;
        [SerializeField] private Button _yesButton;
        [SerializeField] private Button _noButton;

        public GameObject ModalBackdrop => _modalBackdrop;
        public GameObject PaytablePanel => _paytablePanel;
        public GameObject ConfirmPanel => _confirmPanel;
        public Transform PaytableRowsParent => _paytableRowsParent;
        public Button PaytableCloseButton => _paytableCloseButton;
        public TMP_Text ConfirmTitleText => _confirmTitleText;
        public TMP_Text ConfirmMessageText => _confirmMessageText;
        public Button YesButton => _yesButton;
        public Button NoButton => _noButton;
        public bool IsAnyModalOpen => _modalBackdrop != null && _modalBackdrop.activeSelf;

        public void ConfigureReferences(
            GameObject modalBackdrop,
            GameObject paytablePanel,
            GameObject confirmPanel,
            Transform paytableRowsParent,
            Button paytableCloseButton,
            TMP_Text confirmTitleText,
            TMP_Text confirmMessageText,
            Button yesButton,
            Button noButton)
        {
            _modalBackdrop = modalBackdrop;
            _paytablePanel = paytablePanel;
            _confirmPanel = confirmPanel;
            _paytableRowsParent = paytableRowsParent;
            _paytableCloseButton = paytableCloseButton;
            _confirmTitleText = confirmTitleText;
            _confirmMessageText = confirmMessageText;
            _yesButton = yesButton;
            _noButton = noButton;
            HideAll();
        }

        public void ShowPaytable()
        {
            SetModalState(showBackdrop: true, showPaytable: true, showConfirm: false);
        }

        public void ShowConfirm(string title, string message)
        {
            if (_confirmTitleText != null)
            {
                _confirmTitleText.text = title;
            }

            if (_confirmMessageText != null)
            {
                _confirmMessageText.text = message;
            }

            SetModalState(showBackdrop: true, showPaytable: false, showConfirm: true);
        }

        public void HideAll()
        {
            SetModalState(showBackdrop: false, showPaytable: false, showConfirm: false);
        }

        private void SetModalState(bool showBackdrop, bool showPaytable, bool showConfirm)
        {
            if (_modalBackdrop != null)
            {
                _modalBackdrop.SetActive(showBackdrop);
            }

            if (_paytablePanel != null)
            {
                _paytablePanel.SetActive(showPaytable);
            }

            if (_confirmPanel != null)
            {
                _confirmPanel.SetActive(showConfirm);
            }
        }
    }
}
