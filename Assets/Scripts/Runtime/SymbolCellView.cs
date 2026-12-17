using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Displays a single slot symbol sprite inside a masked reel column.
    /// </summary>
    public sealed class SymbolCellView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;

        public Image IconImage => _iconImage;

        public void SetSprite(Sprite sprite)
        {
            if (_iconImage == null)
            {
                return;
            }

            _iconImage.sprite = sprite;
            _iconImage.enabled = sprite != null;
        }
    }
}
