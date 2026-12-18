using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Visual representation of the cabinet pull lever (UP and DOWN sprite states).
    /// </summary>
    public sealed class LeverView : MonoBehaviour
    {
        [SerializeField] private Image _leverImage;
        [SerializeField] private Button _leverButton;
        [SerializeField] private Sprite _upSprite;
        [SerializeField] private Sprite _downSprite;
        [SerializeField] private Vector2 _upAnchoredPosition;
        [SerializeField] private Vector2 _upSize;
        [SerializeField] private Vector2 _downAnchoredPosition;
        [SerializeField] private Vector2 _downSize;

        private Coroutine _pullCoroutine;

        public Image LeverImage => _leverImage;
        public Button LeverButton => _leverButton;

        public void PlayPullAnimation(float holdDownSeconds = 0.28f)
        {
            if (_pullCoroutine != null)
            {
                StopCoroutine(_pullCoroutine);
            }

            _pullCoroutine = StartCoroutine(PullRoutine(Mathf.Max(0.08f, holdDownSeconds)));
        }

        private IEnumerator PullRoutine(float holdDownSeconds)
        {
            SetPulled(true);
            yield return new WaitForSeconds(holdDownSeconds);
            SetPulled(false);
            _pullCoroutine = null;
        }

        public void ConfigureReferences(
            Image leverImage,
            Button leverButton,
            Sprite upSprite,
            Sprite downSprite,
            Vector2 upAnchoredPosition,
            Vector2 upSize,
            Vector2 downAnchoredPosition,
            Vector2 downSize)
        {
            _leverImage = leverImage;
            _leverButton = leverButton;
            _upSprite = upSprite;
            _downSprite = downSprite;
            _upAnchoredPosition = upAnchoredPosition;
            _upSize = upSize;
            _downAnchoredPosition = downAnchoredPosition;
            _downSize = downSize;
            SetPulled(false);
        }

        public void SetPulled(bool pulled)
        {
            if (_leverImage == null)
            {
                return;
            }

            RectTransform rect = _leverImage.rectTransform;
            if (pulled)
            {
                _leverImage.sprite = _downSprite;
                rect.anchoredPosition = _downAnchoredPosition;
                rect.sizeDelta = _downSize;
            }
            else
            {
                _leverImage.sprite = _upSprite;
                rect.anchoredPosition = _upAnchoredPosition;
                rect.sizeDelta = _upSize;
            }
        }
    }
}
