using UnityEngine;

namespace Espale.Shaders
{
    /// <summary>
    /// Sets the look of the shared <see cref="BackgroundBlur"/> from the inspector. Optional: without it, the blur uses its
    /// default values. Put one in the scene, for example on the canvas. The last one enabled wins, and its values stay
    /// after it is disabled.
    /// </summary>
    [AddComponentMenu("Espale/Shaders/Background Blur Settings"), DisallowMultipleComponent]
    public class BackgroundBlurSettings : MonoBehaviour
    {
        [SerializeField, Range(1, BackgroundBlur.MAX_ITERATIONS), Tooltip("How many times the picture is shrunk and blurred. More is blurrier.")]
        private int iterations = 4;

        [SerializeField, Range(.5f, 3f), Tooltip("How far each blur step reaches. High values can show a grid pattern; raise the iterations first.")]
        private float spread = 1.2f;

        [SerializeField, Tooltip("Show the picture with post processing (bloom, vignette, color grading) applied.")]
        private bool includePostProcessing = true;

        private void OnEnable() => Apply();

        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled) Apply();
        }

        private void Apply()
        {
            BackgroundBlur.Iterations = iterations;
            BackgroundBlur.Spread = spread;
            BackgroundBlur.IncludePostProcessing = includePostProcessing;
        }
    }
}
