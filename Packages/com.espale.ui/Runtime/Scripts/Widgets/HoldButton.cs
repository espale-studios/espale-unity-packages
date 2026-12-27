using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Espale.UI
{
    /// <summary>
    /// Makes a <c>Selectable</c>, such as a button, confirm only after it's held down for a while. A fill grows across it
    /// while it's held, and drains back if it's let go too early. Use <see cref="onConfirm"/> instead of the button's
    /// <c>onClick</c>, which is still invoked by a short click.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("How long to hold before it confirms, in seconds.")]
        [Min(.01f)] public float holdDuration = 1f;
        [Tooltip("How many times faster the fill drains than it grows.")]
        [Min(.01f)] public float drainSpeedMultiplier = 3f;
        [Tooltip("Optional, gets stretched from the left edge of its parent to the right edge. Put a Mask on the parent to keep" +
                 " it inside a shape.")]
        [SerializeField] private RectTransform fill;

        [Space] public UnityEvent onConfirm = new ();

        private Selectable selectable;
        private bool isHeld;

        /// <summary>
        /// How much of the hold is completed, from 0 to 1.
        /// </summary>
        public float Progress { get; private set; }

        private void Awake() => selectable = GetComponent<Selectable>();
        private void OnEnable() => ResetHold();
        private void OnDisable() => ResetHold();

        private void Update()
        {
            if (isHeld && !selectable.IsInteractable()) isHeld = false;
            if (!isHeld && Progress <= 0f) return;

            var step = Time.unscaledDeltaTime / Mathf.Max(.01f, holdDuration);
            SetProgress(isHeld ? Progress + step : Progress - step * drainSpeedMultiplier);
            if (!isHeld || Progress < 1f) return;

            // Confirming again needs a new press.
            ResetHold();
            onConfirm.Invoke();
        }

        private void ResetHold()
        {
            isHeld = false;
            SetProgress(0f);
        }

        private void SetProgress(float progress)
        {
            Progress = Mathf.Clamp01(progress);
            if (!fill) return;

            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Progress, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button is PointerEventData.InputButton.Left && selectable.IsInteractable()) isHeld = true;
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button is PointerEventData.InputButton.Left) isHeld = false;
        }

        void IPointerExitHandler.OnPointerExit(PointerEventData eventData) => isHeld = false;
    }
}
