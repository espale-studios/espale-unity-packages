using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Espale.UI
{
    /// <summary>
    /// Makes words in a TextMeshPro text clickable. Mark the words with TextMeshPro's link tag, such as
    /// <c>&lt;link=shop&gt;the shop&lt;/link&gt;</c>, and add a link with the same name to <see cref="links"/> or listen to
    /// <see cref="onLinkClick"/>.
    /// <para>Works with UI texts on every type of canvas (the text needs Raycast Target), and with 3D texts that have a
    /// collider if the camera has a <c>PhysicsRaycaster</c>.</para>
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class HyperLink : MonoBehaviour, IPointerClickHandler, ITextPreprocessor
    {
        private static readonly Regex linkRegex = new ("<link=[^>]*>.*?</link>", RegexOptions.Singleline | RegexOptions.IgnoreCase);

        [Header("Style")]
        [SerializeField] private Color linkColor = Color.green;
        [SerializeField] private bool addUnderlines = true;
        [SerializeField] private bool makeBold = false;

        [Header("Links")]
        [Tooltip("Name is the one in the text's link tag, <link=name>.")]
        public Link[] links = Array.Empty<Link>();
        [Tooltip("Invoked with the link's name for every link, including the ones that are not in the list.")]
        public UnityEvent<string> onLinkClick = new ();

        private TMP_Text text;
        private ITextPreprocessor previousPreprocessor;

        /// <summary>
        /// Color of the links.
        /// </summary>
        public Color LinkColor
        {
            get => linkColor;
            set { linkColor = value; RefreshText(); }
        }

        /// <summary>
        /// Whether the links are underlined.
        /// </summary>
        public bool AddUnderlines
        {
            get => addUnderlines;
            set { addUnderlines = value; RefreshText(); }
        }

        /// <summary>
        /// Whether the links are bold.
        /// </summary>
        public bool MakeBold
        {
            get => makeBold;
            set { makeBold = value; RefreshText(); }
        }

        private void Awake() => text = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            // The links are styled while the text is being processed, so the text itself never changes and anything can set it.
            previousPreprocessor = text.textPreprocessor;
            text.textPreprocessor = this;
            RefreshText();
        }

        private void OnDisable()
        {
            if (!text) return;

            if (ReferenceEquals(text.textPreprocessor, this)) text.textPreprocessor = previousPreprocessor;
            previousPreprocessor = null;
            RefreshText();
        }

#if UNITY_EDITOR
        private void OnValidate() => RefreshText();
#endif

        private void RefreshText()
        {
            if (!text) return;

            // Only changes to the text make it get processed again.
            text.havePropertiesChanged = true;
            text.SetVerticesDirty();
            text.SetLayoutDirty();
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            // The camera is null for an overlay canvas, which is what TextMeshPro expects.
            var linkIndex = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
            if (linkIndex < 0) return;

            var linkName = text.textInfo.linkInfo[linkIndex].GetLinkID();
            foreach (var link in links)
            {
                if (link.name != linkName) continue;

                link.onClick?.Invoke();
                break;
            }

            onLinkClick.Invoke(linkName);
        }

        string ITextPreprocessor.PreprocessText(string originalText)
        {
            if (previousPreprocessor != null) originalText = previousPreprocessor.PreprocessText(originalText);
            if (string.IsNullOrEmpty(originalText)) return originalText;

            // The underline takes the color it starts with, so it must be inside the color tag.
            var start = $"<color=#{ColorUtility.ToHtmlStringRGBA(linkColor)}>";
            var end = "</color>";
            if (addUnderlines) (start, end) = (start + "<u>", "</u>" + end);
            if (makeBold) (start, end) = (start + "<b>", "</b>" + end);

            return linkRegex.Replace(originalText, match => start + match.Value + end);
        }

        /// <summary>
        /// A named link and what happens when it's clicked.
        /// </summary>
        [Serializable]
        public struct Link
        {
            /// <summary>
            /// The name in the text's link tag, <c>&lt;link=name&gt;</c>.
            /// </summary>
            public string name;
            /// <summary>
            /// Invoked when the link is clicked.
            /// </summary>
            public UnityEvent onClick;
        }
    }
}
