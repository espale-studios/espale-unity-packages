using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Espale.Shaders
{
    /// <summary>
    /// Draws screen-space outlines around any set of renderers. The renderers of one outline share a single merged
    /// silhouette, so an object made of many parts gets one line around it, and every object keeps its own materials.
    /// Outlines are drawn over everything, so they also show through walls.
    ///
    /// It needs no renderer feature or scene setup, and it costs nothing while there are no outlines.
    /// </summary>
    /// <example>
    /// <code>
    /// var outline = SelectionOutline.Add(selectedObject, Color.yellow);
    /// // ...later
    /// outline.Remove();
    /// </code>
    /// </example>
    public static class SelectionOutline
    {
        /// <summary>How many outlines can be drawn at once. Extra ones are skipped with a warning.</summary>
        public const int MAX_OUTLINES = 32; // Keep in sync with MAX_OUTLINES in SelectionOutline.shader.

        private const string SHADER_RESOURCE = "Espale Shaders/SelectionOutline";
        private const float REFERENCE_HEIGHT = 1080f;
        private const int MASK_PASS = 0;
        private const int OUTLINE_PASS = 1;

        private static readonly int maskId = Shader.PropertyToID("_EspaleOutlineMask");
        private static readonly int maskSizeId = Shader.PropertyToID("_EspaleOutlineMaskSize");
        private static readonly int maskValueId = Shader.PropertyToID("_EspaleOutlineMaskValue");
        private static readonly int colorsId = Shader.PropertyToID("_EspaleOutlineColors");
        private static readonly int widthId = Shader.PropertyToID("_EspaleOutlineWidth");

        private static readonly List<OutlineHandle> outlines = new();

        // Refilled for every camera that draws outlines.
        private static readonly List<OutlineHandle> visibleOutlines = new();
        private static readonly Vector4[] colors = new Vector4[MAX_OUTLINES];

        private static float width = 3f;
        private static Material material;
        private static MaskPass maskPass;
        private static OutlinePass outlinePass;
        private static bool isRunning;
        private static bool warnedAboutLimit;

        /// <summary>
        /// Width of all outlines, in pixels on a 1080p screen, from 0.5 to 8. It keeps the same share of the screen at other
        /// resolutions, but is never drawn wider than 8 real pixels. Default: 3.
        /// </summary>
        public static float Width
        {
            get => width;
            set => width = Mathf.Clamp(value, .5f, 8f);
        }

        /// <summary>
        /// Whether outlines are drawn after post processing, which keeps their exact color. Turn it off to let bloom,
        /// color grading and other effects change them too. Default: true.
        /// </summary>
        public static bool AfterPostProcessing { get; set; } = true;

        /// <summary>The camera that shows the outlines. Leave it null to use <see cref="Camera.main"/>.</summary>
        public static Camera TargetCamera { get; set; }

        /// <summary>Outlines a set of renderers as one shape.</summary>
        /// <param name="renderers">The renderers to outline. The list is copied; change it later with <see cref="OutlineHandle.SetRenderers"/>.</param>
        /// <param name="color">Color of the outline, white if left out. Its alpha fades the outline.</param>
        /// <returns>A handle to change or remove the outline with.</returns>
        public static OutlineHandle Add(IEnumerable<Renderer> renderers, Color? color = null)
        {
            var outline = new OutlineHandle { Color = color ?? Color.white };
            outline.SetRenderers(renderers);
            outlines.Add(outline);
            Start();
            return outline;
        }

        /// <summary>
        /// Outlines every renderer under <paramref name="root"/> as one shape. Renderers added to it later aren't included;
        /// call <see cref="OutlineHandle.SetRenderers"/> to update them.
        /// </summary>
        /// <param name="root">The object to outline, together with its children.</param>
        /// <param name="color">Color of the outline, white if left out. Its alpha fades the outline.</param>
        /// <returns>A handle to change or remove the outline with.</returns>
        public static OutlineHandle Add(GameObject root, Color? color = null) =>
            Add(root ? root.GetComponentsInChildren<Renderer>(true) : null, color);

        /// <summary>Stops drawing an outline. Null and already removed outlines are ignored.</summary>
        /// <param name="outline">The handle returned by <c>Add</c>.</param>
        public static void Remove(OutlineHandle outline)
        {
            if (outline == null) return;
            if (outlines.Remove(outline) && outlines.Count == 0) Stop();
        }

        // Statics survive play mode exits when domain reload is off, so start clean every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            outlines.Clear();
            visibleOutlines.Clear();
            Stop();
            width = 3f;
            AfterPostProcessing = true;
            TargetCamera = null;
            warnedAboutLimit = false;
        }

        private static void Start()
        {
            if (isRunning) return;

            var shader = Resources.Load<Shader>(SHADER_RESOURCE);
            if (!shader)
            {
                Debug.LogWarning("SelectionOutline: the outline shader is missing, outlines are off.");
                return;
            }

            material = CoreUtils.CreateEngineMaterial(shader);
            maskPass = new MaskPass();
            outlinePass = new OutlinePass();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            Application.quitting += Stop;
            isRunning = true;
        }

        private static void Stop()
        {
            if (!isRunning) return;
            isRunning = false;

            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Application.quitting -= Stop;
            maskPass.Dispose();
            maskPass = null;
            outlinePass = null;
            CoreUtils.Destroy(material);
            material = null;
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;
            if (camera != (TargetCamera ? TargetCamera : Camera.main)) return;
            if (!UniversalRenderPipeline.asset || !CollectVisibleOutlines()) return;

            var renderer = camera.GetUniversalAdditionalCameraData().scriptableRenderer;
            if (renderer == null) return;

            // URP only keeps the picture readable after post processing for passes on exactly this event. Passes on the same
            // event run in the order they're queued.
            var passEvent = AfterPostProcessing
                ? RenderPassEvent.AfterRenderingPostProcessing
                : RenderPassEvent.BeforeRenderingPostProcessing;
            maskPass.renderPassEvent = passEvent;
            outlinePass.renderPassEvent = passEvent;
            renderer.EnqueuePass(maskPass);
            renderer.EnqueuePass(outlinePass);
        }

        /// <summary>Picks the outlines to draw and their colors. Returns false if there are none.</summary>
        private static bool CollectVisibleOutlines()
        {
            visibleOutlines.Clear();
            foreach (var outline in outlines)
                if (outline.Visible && outline.Color.a > 0f && outline.UpdateSize()) visibleOutlines.Add(outline);

            // Biggest first, so small objects are drawn over big ones in the mask and keep their own line, like a book on a shelf.
            if (visibleOutlines.Count > 1) visibleOutlines.Sort((a, b) => b.size.CompareTo(a.size));

            if (visibleOutlines.Count > MAX_OUTLINES)
            {
                visibleOutlines.RemoveRange(MAX_OUTLINES, visibleOutlines.Count - MAX_OUTLINES);
                if (!warnedAboutLimit) Debug.LogWarning($"SelectionOutline: more than {MAX_OUTLINES} outlines, the smallest ones are skipped.");
                warnedAboutLimit = true;
            }

            // Vector arrays don't get the color space conversion that color properties do.
            var isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (var i = 0; i < visibleOutlines.Count; i++)
                colors[i] = isLinear ? visibleOutlines[i].Color.linear : visibleOutlines[i].Color;

            return visibleOutlines.Count > 0;
        }

        /// <summary>Size of the camera's color target, which the mask matches pixel for pixel.</summary>
        private static Vector2Int GetTargetSize(ref CameraData cameraData)
        {
            var target = cameraData.renderer.cameraColorTargetHandle;
            return target != null && target.rt != null
                ? new Vector2Int(target.rt.width, target.rt.height)
                : new Vector2Int(cameraData.camera.pixelWidth, cameraData.camera.pixelHeight);
        }

        /// <summary>Draws the silhouette of each outline into a mask, as its index + 1. Zero means empty.</summary>
        private class MaskPass : ScriptableRenderPass
        {
            private readonly ProfilingSampler sampler = new("Espale Outline Mask");
            private RTHandle mask;

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (!material) return;

                ref var cameraData = ref renderingData.cameraData;
                var size = GetTargetSize(ref cameraData);
                var descriptor = new RenderTextureDescriptor(size.x, size.y, GraphicsFormat.R8_UNorm, 0) { msaaSamples = 1 };
                RenderingUtils.ReAllocateIfNeeded(ref mask, descriptor, FilterMode.Point, TextureWrapMode.Clamp, name: "_EspaleOutlineMask");

                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                {
                    // Post processing can leave other matrices behind. The projection is flipped the same way as the color
                    // target, so both have the same pixel layout.
                    CoreUtils.SetRenderTarget(cmd, mask, ClearFlag.Color, Color.clear);
                    RenderingUtils.SetViewAndProjectionMatrices(cmd, cameraData.GetViewMatrix(), cameraData.GetGPUProjectionMatrix(), false);

                    for (var i = 0; i < visibleOutlines.Count; i++)
                    {
                        cmd.SetGlobalFloat(maskValueId, (i + 1) / 255f);
                        visibleOutlines[i].Draw(cmd, material, MASK_PASS);
                    }

                    cmd.SetGlobalTexture(maskId, mask);
                    cmd.SetGlobalVector(maskSizeId, new Vector4(size.x, size.y, 0f, 0f));
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public void Dispose()
            {
                mask?.Release();
                mask = null;
            }
        }

        /// <summary>Draws the lines around the mask onto the camera's picture.</summary>
        private class OutlinePass : ScriptableRenderPass
        {
            private readonly ProfilingSampler sampler = new("Espale Outline");

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (!material) return;

                ref var cameraData = ref renderingData.cameraData;
                var size = GetTargetSize(ref cameraData);

                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                {
                    cmd.SetGlobalFloat(widthId, Mathf.Clamp(width * size.y / REFERENCE_HEIGHT, 1f, 8f));
                    cmd.SetGlobalVectorArray(colorsId, colors);
                    CoreUtils.SetRenderTarget(cmd, cameraData.renderer.cameraColorTargetHandle);
                    cmd.DrawProcedural(Matrix4x4.identity, material, OUTLINE_PASS, MeshTopology.Triangles, 3);
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
