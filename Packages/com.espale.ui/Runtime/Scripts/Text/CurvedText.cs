using TMPro;
using UnityEngine;

namespace Espale.UI
{
    /// <summary>
    /// Bends a TextMeshPro text along an arc. It's applied again every time the text changes. Underlines, strikethroughs and
    /// highlights are not bent.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(TMP_Text))]
    public class CurvedText : MonoBehaviour
    {
        [Tooltip("Radius of the arc in the text's units. A smaller radius bends more, a negative one bends the other way and 0" +
                 " is flat.")]
        [SerializeField] private float radius = 1500f;

        private TMP_Text text;

        /// <summary>
        /// Radius of the arc in the text's units. A smaller radius bends more, a negative one bends the other way and 0 is
        /// flat.
        /// </summary>
        public float Radius
        {
            get => radius;
            set
            {
                if (Mathf.Approximately(radius, value)) return;
                radius = value;
                if (isActiveAndEnabled && text) text.ForceMeshUpdate();
            }
        }

        private void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            text.ForceMeshUpdate();
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            // Make the text flat again.
            if (text) text.ForceMeshUpdate();
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled && text) text.ForceMeshUpdate();
        }

        private void OnTextChanged(Object changedText)
        {
            if (changedText == text) Bend();
        }

        private void Bend()
        {
            if (Mathf.Approximately(radius, 0f)) return;

            var textInfo = text.textInfo;
            var centerX = text.rectTransform.rect.center.x;

            for (var i = 0; i < textInfo.characterCount; i++)
            {
                var character = textInfo.characterInfo[i];
                if (!character.isVisible) continue;

                var vertices = textInfo.meshInfo[character.materialReferenceIndex].vertices;
                var pivot = GetPivot(character);

                for (var j = character.vertexIndex; j < character.vertexIndex + 4; j++)
                    vertices[j] = BendVertex(vertices[j], pivot, centerX, radius);
            }

            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        /// <summary>
        /// Returns the point a character turns around, which is the middle of its baseline.
        /// </summary>
        /// <param name="character">Character to get the pivot of.</param>
        public static Vector3 GetPivot(TMP_CharacterInfo character)
            => new ((character.bottomLeft.x + character.topRight.x) * .5f, character.baseLine, 0f);

        /// <summary>
        /// Returns where a vertex of a flat character ends up on the arc. Useful for bending something else together with the
        /// text, such as an effect on a character.
        /// </summary>
        /// <param name="vertex">Position of the vertex on the flat text.</param>
        /// <param name="pivot">Pivot of the vertex's character, see <see cref="GetPivot"/>.</param>
        /// <param name="centerX">The x position of the arc's middle.</param>
        /// <param name="radius">Radius of the arc, 0 is flat.</param>
        public static Vector3 BendVertex(Vector3 vertex, Vector3 pivot, float centerX, float radius)
        {
            if (Mathf.Approximately(radius, 0f)) return vertex;

            var angle = (pivot.x - centerX) / radius;
            var pivotOnArc = new Vector3(
                centerX + Mathf.Sin(angle) * radius,
                pivot.y - (1f - Mathf.Cos(angle)) * radius,
                0f
            );

            return pivotOnArc + Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg) * (vertex - pivot);
        }
    }
}
