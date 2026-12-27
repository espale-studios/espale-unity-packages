using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Espale.UI
{
    /// <summary>
    /// The box that shows the tooltips of <see cref="TooltipTarget"/>s. It follows the pointer and stays on the screen. Add one
    /// to each scene, either on its own canvas like the <c>Espale Tooltip</c> prefab or inside another one.
    /// </summary>
    public class TooltipView : MonoBehaviour
    {
        /// <summary>
        /// The active tooltip box, <c>null</c> if there isn't any.
        /// </summary>
        public static TooltipView Instance { get; private set; }

        [Tooltip("The part that moves and gets hidden. Must be a child of this object.")]
        [SerializeField] private RectTransform box;
        [SerializeField] private TMP_Text text;
        [Tooltip("Distance from the pointer to the top left corner of the box.")]
        [SerializeField] private Vector2 offset = new (18f, -22f);

        private Canvas rootCanvas;
        private RectTransform area;
        private Object owner;
        private PointerEventData pointer;

        // Statics are kept between play modes when domain reload is turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            area = (RectTransform) box.parent;
            box.pivot = new Vector2(0f, 1f);
            box.gameObject.SetActive(false);
        }

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;

            owner = null;
            box.gameObject.SetActive(false);
        }

        // The pointer moves during the frame, so follow it at the end.
        private void LateUpdate()
        {
            if (!box.gameObject.activeSelf) return;

            // The owner got destroyed.
            if (!owner) box.gameObject.SetActive(false);
            else FollowPointer();
        }

        /// <summary>
        /// Shows the tooltip next to the pointer, replaces the current one if there is any. Hides it if the message is empty.
        /// </summary>
        /// <param name="source">Object the tooltip belongs to.</param>
        /// <param name="message">Text of the tooltip.</param>
        /// <param name="pointer">The pointer to follow, from the event that started the hover.</param>
        /// <param name="centered">Whether the text is centered instead of left aligned.</param>
        public void Show(Object source, string message, PointerEventData pointer, bool centered = false)
        {
            if (string.IsNullOrEmpty(message))
            {
                Hide(source);
                return;
            }

            owner = source;
            this.pointer = pointer;
            text.text = message;
            text.horizontalAlignment = centered ? HorizontalAlignmentOptions.Center : HorizontalAlignmentOptions.Left;

            if (!box.gameObject.activeSelf)
            {
                box.gameObject.SetActive(true);
                // The size of the box is only known after its layout is built.
                LayoutRebuilder.ForceRebuildLayoutImmediate(box);
            }

            FollowPointer();
        }

        /// <summary>
        /// Hides the tooltip if it belongs to the given object.
        /// </summary>
        /// <param name="source">Object the tooltip belongs to.</param>
        public void Hide(Object source)
        {
            if (!source || owner != source) return;

            owner = null;
            box.gameObject.SetActive(false);
        }

        private void FollowPointer()
        {
            if (!rootCanvas) rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            var canvasCamera = rootCanvas.renderMode is RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pointer.position, canvasCamera, out var point))
                return;

            var bounds = area.rect;
            var size = box.rect.size;
            var position = point + offset;

            // Move to the other side of the pointer if there isn't enough space.
            if (position.x + size.x > bounds.xMax) position.x = point.x - offset.x - size.x;
            if (position.y - size.y < bounds.yMin) position.y = point.y - offset.y + size.y;

            // If it doesn't fit there either, stay on the screen.
            position.x = Mathf.Max(bounds.xMin, Mathf.Min(position.x, bounds.xMax - size.x));
            position.y = Mathf.Min(bounds.yMax, Mathf.Max(position.y, bounds.yMin + size.y));

            box.localPosition = new Vector3(position.x, position.y, 0f);
        }
    }
}
