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

        /// <summary>Size of the outlined shape in the world, used to sort outlines.</summary>
        internal float size;

        private readonly List<Item> items = new();

        internal OutlineHandle() { }

        /// <summary>Replaces the outlined renderers. Null or an empty list outlines nothing.</summary>
        /// <param name="renderers">The renderers to outline as one shape. The list is copied.</param>
        public void SetRenderers(IEnumerable<Renderer> renderers)
        {
            items.Clear();
            if (renderers == null) return;

            foreach (var renderer in renderers)
            {
                // Particles have no solid shape to draw a line around.
                if (!renderer || renderer is ParticleSystemRenderer) continue;
                items.Add(new Item { renderer = renderer, subMeshCount = GetSubMeshCount(renderer) });
            }
        }

        /// <summary>Stops drawing this outline. Same as <see cref="SelectionOutline.Remove"/>.</summary>
        public void Remove() => SelectionOutline.Remove(this);

        /// <summary>Measures the renderers that can be seen. Returns false if there are none.</summary>
        internal bool UpdateSize()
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
            foreach (var item in items)
            {
                if (!item.renderer || !IsShown(item.renderer)) continue;
                for (var i = 0; i < item.subMeshCount; i++) cmd.DrawRenderer(item.renderer, material, i, pass);
            }
        }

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
