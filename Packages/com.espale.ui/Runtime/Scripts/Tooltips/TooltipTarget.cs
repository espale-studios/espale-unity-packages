using System;
using Espale.Localization;
using Espale.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Espale.UI
{
    /// <summary>
    /// Shows a tooltip in the scene's <see cref="TooltipView"/> while the pointer is over this object. The text comes from
    /// <see cref="textProvider"/> if there is one, then from the localization key, then from <see cref="text"/>. The object, or
    /// one of its children, needs a graphic with Raycast Target.
    /// </summary>
    public class TooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float REFRESH_INTERVAL = .1f;

        [Tooltip("Optional, used instead of the text below.")]
        [LocalizedKey] public string localizationKey;
        [TextArea] public string text;
        [Tooltip("If set to true, the tooltip's text is centered instead of left aligned.")]
        public bool centered = false;

        /// <summary>
        /// Returns the tooltip's text. It's called about ten times a second while the tooltip is open, so the text can change
        /// with the game.
        /// </summary>
        public Func<string> textProvider;

        private PointerEventData pointer;
        private TooltipTarget parent;
        private int hoveredChildCount;
        private float nextRefreshTime;

        /// <summary>
        /// Whether the pointer is over this object or over one of its children.
        /// </summary>
        public bool IsHovered => pointer != null;

        private void OnDisable() => StopHovering();

        private void Update()
        {
            // While the pointer is over a target inside this one, that target's tooltip is shown.
            if (!IsHovered || hoveredChildCount > 0 || Time.unscaledTime < nextRefreshTime) return;

            nextRefreshTime = Time.unscaledTime + REFRESH_INTERVAL;
            if (TooltipView.Instance) TooltipView.Instance.Show(this, GetText(), pointer, centered);
        }

        private string GetText()
        {
            if (textProvider != null) return textProvider();
            return string.IsNullOrEmpty(localizationKey) ? text : Localizator.GetString(localizationKey);
        }

        void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
        {
            if (IsHovered) return;

            pointer = eventData;
            nextRefreshTime = 0f;

            parent = transform.parent ? transform.parent.GetComponentInParent<TooltipTarget>() : null;
            if (parent) parent.hoveredChildCount++;

            if (TooltipView.Instance) TooltipView.Instance.Hide(parent);
            else BetterDebug.LogWarning($"There is no active {nameof(TooltipView)} to show the tooltip of {gameObject.name}.");
        }

        void IPointerExitHandler.OnPointerExit(PointerEventData eventData) => StopHovering();

        private void StopHovering()
        {
            if (!IsHovered) return;

            pointer = null;
            if (parent)
            {
                parent.hoveredChildCount--;
                parent.nextRefreshTime = 0f;
                parent = null;
            }

            if (TooltipView.Instance) TooltipView.Instance.Hide(this);
        }
    }
}
