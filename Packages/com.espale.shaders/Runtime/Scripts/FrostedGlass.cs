using UnityEngine;

namespace Espale.Shaders
{
    /// <summary>
    /// Keeps the shared <see cref="BackgroundBlur"/> running while this object is enabled. Add it next to every
    /// <c>Image</c> whose material uses the <c>Espale/UI/Frosted Glass</c> shader. Without it the glass is drawn as a flat
    /// tinted panel, unless another enabled panel keeps the blur running.
    /// </summary>
    [AddComponentMenu("Espale/Shaders/Frosted Glass"), RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
    public class FrostedGlass : MonoBehaviour
    {
        private void OnEnable() => BackgroundBlur.AddUser(this);
        private void OnDisable() => BackgroundBlur.RemoveUser(this);
    }
}
