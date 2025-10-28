using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rimaethon.Runtime.UI
{
    public class UIButton : MonoBehaviour,IPointerClickHandler,IPointerDownHandler,IPointerUpHandler
    {
        protected Button Button;
        protected Vector3 OriginalScale=>Vector3.one;
        protected Tween ScaleDownTween;
        protected Tween ScaleUpTween;
        protected RectTransform RectTransform;

        public void OnPointerClick(PointerEventData eventData)
        {
            Debug.Log($"[UIButton] OnPointerClick received on {gameObject.name}");
            Debug.Log($"[UIButton] Button null? {Button == null}, isActiveAndEnabled: {(Button != null ? Button.isActiveAndEnabled.ToString() : "N/A")}, interactable: {(Button != null ? Button.interactable.ToString() : "N/A")}");

            if(Button == null || !Button.interactable)
            {
                Debug.LogWarning($"[UIButton] Button {gameObject.name} is null or not interactable, ignoring click");
                return;
            }
            Debug.Log($"[UIButton] Calling DoOnClick on {gameObject.name}");
            DoOnClick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if(!Button.isActiveAndEnabled)
                return;
            DoOnPointerDown();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if(!Button.isActiveAndEnabled)
                return;
            DoOnPointerUp();
        }

        protected virtual void Awake()
        {
            Button = GetComponent<Button>();
            RectTransform = GetComponent<RectTransform>();

            // Ensure button is interactable by default
            if (Button != null)
            {
                Button.interactable = true;
                Debug.Log($"[UIButton] Awake - {gameObject.name} Button set to interactable");
            }
        }

        protected virtual void OnEnable()
        {
            transform.localScale = OriginalScale;
        }

        protected virtual void OnDisable()
        {
            ScaleDownTween.Kill();
            ScaleUpTween.Kill();
        }

        protected virtual void DoOnClick()
        {
            ScaleDownTween.Kill();
            ScaleUpTween.Kill();
            if (AudioManager.Instance != null) // FIX: Null check to prevent crash if AudioManager not set up
                AudioManager.Instance.PlaySFX(SFXClips.UIButtonSound);
            RectTransform.localScale = OriginalScale;
        }

        protected virtual void DoOnPointerDown()
        {
            ScaleDownTween=RectTransform.DOScale(OriginalScale * 0.95f, 0.075f).SetUpdate(UpdateType.Fixed);
        }

        protected virtual void DoOnPointerUp()
        {
            ScaleUpTween=RectTransform.DOScale(OriginalScale, 0.075f).SetUpdate(UpdateType.Fixed);
        }
    }
}
