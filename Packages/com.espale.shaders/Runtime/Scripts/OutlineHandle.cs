using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Espale.Shaders
{
    /// <summary>
    /// One outline drawn by <see cref="SelectionOutline"/>. Create it with <c>SelectionOutline.Add</c>. Its values can be
    /// changed at any time and apply on the next frame.
    /// </summary>
    public sealed class OutlineHandle
    {
        /// <summary>Color of the outline. Its alpha fades the outline.</summary>
        public Color Color { get; set; } = Color.white;

        /// <summary>Whether the outline is drawn. Turn it off to hide the outline without removing it.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>Whether the line is dashed. <see cref="SelectionOutline.DashLength"/> sets the length of the dashes.</summary>
        public bool Dashed { get; set; }

        /// <summary>
        /// Fills the list of renderers to outline, for objects whose parts change while they're outlined. It's called every
        /// frame before drawing, with an empty list. Null uses the renderers from <see cref="SetRenderers"/>.
        /// </summary>
        /// <remarks>
        /// Use the overloads that fill a list, such as <c>GetComponentsInChildren(false, list)</c>, to not allocate memory
        /// every frame. An empty list draws nothing. Remove the outline when the object is destroyed.
        /// </remarks>
        public Action<List<Renderer>> CollectRenderers { get; set; }

        /// <summary>
        /// Draws the outlined objects once more with this material, for example to put a pattern on them. Null draws nothing
        /// extra. It's only drawn while the outline is.
        /// </summary>
        /// <remarks>
        /// Uses the first pass of the material, on every submesh, before post processing. The camera's depth is bound, so
        /// <c>ZTest LEqual</c> in the shader keeps it to the visible surfaces. The shader can read the globals
        /// <c>_EspaleOutlineOverlayAmount</c> (<see cref="OverlayAmount"/>) and <c>_EspaleOutlinePixelScale</c> (the height of
        /// the picture / 1080).
        /// </remarks>
        public Material Overlay { get; set; }

        /// <summary>
        /// How strong the <see cref="Overlay"/> is, from 0 (not drawn) to 1. The overlay's shader has to use it.
        /// </summary>
        public float OverlayAmount
        {
            get => overlayAmount;
            set => overlayAmount = Mathf.Clamp01(value);
        }

        internal bool HasOverlay => Overlay && overlayAmount > 0f;

        /// <summary>Size of the outlined shape in the world, used to sort outlines.</summary>
        internal float size;

        // Shared, as only one outline is collected at a time.
        private static readonly List<Renderer> rendererBuffer = new();

        private readonly List<Item> items = new();
        private readonly List<Item> collectedItems = new();
        private List<Item> drawnItems; // One of the two above.
        private float overlayAmount = 1f;

        internal OutlineHandle() { }

        /// <summary>Replaces the outlined renderers. Null or an empty list outlines nothing.</summary>
        /// <param name="renderers">The renderers to outline as one shape. The list is copied.</param>
        public void SetRenderers(IEnumerable<Renderer> renderers)
        {
            items.Clear();
            if (renderers == null) return;

            foreach (var renderer in renderers) AddItem(items, renderer);
        }

        private static void AddItem(List<Item> list, Renderer renderer)
        {
            // Particles have no solid shape to draw a line around.
            if (!renderer || renderer is ParticleSystemRenderer) return;
            list.Add(new Item { renderer = renderer, subMeshCount = GetSubMeshCount(renderer) });
        }

        /// <summary>Stops drawing this outline. Same as <see cref="SelectionOutline.Remove"/>.</summary>
        public void Remove() => SelectionOutline.Remove(this);

        /// <summary>
        /// Collects the renderers if they change every frame, and measures the ones that can be seen. Returns false if there
        /// are none.
        /// </summary>
        internal bool Prepare()
        {
            drawnItems = CollectRenderers == null ? items : Collect();
            return UpdateSize(drawnItems);
        }

        private List<Item> Collect()
        {
            collectedItems.Clear();
            rendererBuffer.Clear();
            try
            {
                CollectRenderers(rendererBuffer);
                foreach (var renderer in rendererBuffer) AddItem(collectedItems, renderer);
            }
            catch (Exception e)
            {
                // It runs while the camera renders, where an exception would take the whole picture with it.
                Debug.LogException(e);
            }
            rendererBuffer.Clear();
            return collectedItems;
        }

        private bool UpdateSize(List<Item> items)
        {
            var hasBounds = false;
            var bounds = new Bounds();
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var renderer = items[i].renderer;
                if (!renderer)
                {
                    items.RemoveAt(i); // It was destroyed.
                    continue;
                }
                if (!IsShown(renderer)) continue;

                if (hasBounds) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                hasBounds = true;
            }

            size = bounds.size.sqrMagnitude;
            return hasBounds;
        }

        internal void Draw(CommandBuffer cmd, Material material, int pass)
        {
            if (drawnItems == null) return;
            foreach (var item in drawnItems)
            {
                if (!item.renderer || !IsShown(item.renderer)) continue;
                for (var i = 0; i < item.subMeshCount; i++) cmd.DrawRenderer(item.renderer, material, i, pass);
            }
        }

        // Renderers with forceRenderingOff count as shown on purpose, so an invisible mesh can be used only for its outline.
        private static bool IsShown(Renderer renderer) => renderer.enabled && renderer.gameObject.activeInHierarchy;

        private static int GetSubMeshCount(Renderer renderer)
        {
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
            return mesh ? mesh.subMeshCount : 1;
        }

        private struct Item
        {
            public Renderer renderer;
            public int subMeshCount;
        }
    }
}
