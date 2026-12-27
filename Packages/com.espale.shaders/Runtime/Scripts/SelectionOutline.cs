using System;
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
    /// <remarks>
    /// Other shaders can read the silhouettes from two globals. <c>_EspaleOutlineMask</c> is a texture with one pixel for each
    /// pixel of the camera's picture: 0 is empty, anything else is an outlined object. The value is the position of its outline
    /// in the frame + 1, over 255. <c>_EspaleOutlineMaskSize</c> has its width and height in x and y. Both are only up to date
    /// between <see cref="BeforeOutlines"/> and the next frame, see also <see cref="AlwaysDrawMask"/>.
    /// </remarks>
    public static class SelectionOutline
    {
        /// <summary>How many outlines can be drawn at once. Extra ones are skipped with a warning.</summary>
        public const int MAX_OUTLINES = 64; // Keep in sync with MAX_OUTLINES in SelectionOutline.shader.

        private const string SHADER_RESOURCE = "Espale Shaders/SelectionOutline";
        private const float REFERENCE_HEIGHT = 1080f;
        private const int MASK_PASS = 0;
        private const int OUTLINE_PASS = 1;
        private const float DEFAULT_WIDTH = 3f;
        private const float DEFAULT_DASH_LENGTH = 9f;

        private static readonly int maskId = Shader.PropertyToID("_EspaleOutlineMask");
        private static readonly int maskSizeId = Shader.PropertyToID("_EspaleOutlineMaskSize");
        private static readonly int maskValueId = Shader.PropertyToID("_EspaleOutlineMaskValue");
        // The size of a global array can't change until the editor restarts. When MAX_OUTLINES changes, rename these too.
        private static readonly int colorsId = Shader.PropertyToID("_EspaleOutlineColors64");
        private static readonly int dashedId = Shader.PropertyToID("_EspaleOutlineDashed64");
        private static readonly int dashLengthId = Shader.PropertyToID("_EspaleOutlineDashLength");
        private static readonly int pixelScaleId = Shader.PropertyToID("_EspaleOutlinePixelScale");
        private static readonly int overlayAmountId = Shader.PropertyToID("_EspaleOutlineOverlayAmount");
        private static readonly int widthId = Shader.PropertyToID("_EspaleOutlineWidth");

        private static readonly List<OutlineHandle> outlines = new();

        // Refilled for every camera that draws outlines.
        private static readonly List<OutlineHandle> visibleOutlines = new();
        private static readonly Vector4[] colors = new Vector4[MAX_OUTLINES];
        private static readonly float[] dashed = new float[MAX_OUTLINES];

        private static float width = DEFAULT_WIDTH;
        private static float dashLength = DEFAULT_DASH_LENGTH;
        private static bool alwaysDrawMask;
        private static Material material;
        private static OverlayPass overlayPass;
        private static MaskPass maskPass;
        private static OutlinePass outlinePass;
        private static bool isRunning;
        private static bool isQuitting;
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
        /// Length of the dashes of outlines with <see cref="OutlineHandle.Dashed"/>, in pixels on a 1080p screen. It keeps the
        /// same share of the screen at other resolutions, but is never shorter than 2 real pixels. Default: 9.
        /// </summary>
        public static float DashLength
        {
            get => dashLength;
            set => dashLength = Mathf.Max(0f, value);
        }

        /// <summary>
        /// Whether outlines are drawn after post processing, which keeps their exact color. Turn it off to let bloom,
        /// color grading and other effects change them too. Default: true.
        /// </summary>
        public static bool AfterPostProcessing { get; set; } = true;

        /// <summary>The camera that shows the outlines. Leave it null to use <see cref="Camera.main"/>.</summary>
        public static Camera TargetCamera { get; set; }

        /// <summary>
        /// Draws the mask and raises <see cref="BeforeOutlines"/> even while there is nothing to outline, so that what reads the
        /// mask finds an empty one instead of an old one. Turn it off when you don't need it anymore. Default: false.
        /// </summary>
        public static bool AlwaysDrawMask
        {
            get => alwaysDrawMask;
            set
            {
                alwaysDrawMask = value;
                UpdateRunning();
            }
        }

        /// <summary>
        /// Raised every frame between the silhouettes and the lines. Queue your own passes on the given renderer, with the given
        /// event as their <c>renderPassEvent</c>, to draw over the scene but under the lines. They can read
        /// <c>_EspaleOutlineMask</c>, for example to leave the outlined objects uncovered.
        /// </summary>
        /// <remarks>
        /// Only the camera's color is bound when your passes start. Set your own targets if you need more. It isn't raised while
        /// there is nothing to outline, unless <see cref="AlwaysDrawMask"/> is on.
        /// </remarks>
        public static event Action<ScriptableRenderer, RenderPassEvent> BeforeOutlines;

        /// <summary>Outlines a set of renderers as one shape.</summary>
        /// <param name="renderers">The renderers to outline. The list is copied; change it later with <see cref="OutlineHandle.SetRenderers"/>.</param>
        /// <param name="color">Color of the outline, white if left out. Its alpha fades the outline.</param>
        /// <returns>A handle to change or remove the outline with.</returns>
        public static OutlineHandle Add(IEnumerable<Renderer> renderers, Color? color = null)
        {
            var outline = new OutlineHandle { Color = color ?? Color.white };
            outline.SetRenderers(renderers);
            return Add(outline);
        }

        /// <summary>
        /// Outlines an object whose parts change while it's outlined, by asking for its renderers every frame.
        /// </summary>
        /// <param name="collectRenderers">Fills the empty list it gets, see <see cref="OutlineHandle.CollectRenderers"/>.</param>
        /// <param name="color">Color of the outline, white if left out. Its alpha fades the outline.</param>
        /// <returns>A handle to change or remove the outline with.</returns>
        public static OutlineHandle Add(Action<List<Renderer>> collectRenderers, Color? color = null) =>
            Add(new OutlineHandle { Color = color ?? Color.white, CollectRenderers = collectRenderers });

        private static OutlineHandle Add(OutlineHandle outline)
        {
            outlines.Add(outline);
            UpdateRunning();
            return outline;
        }

        /// <summary>
        /// Outlines every renderer under <paramref name="root"/> as one shape. Renderers added to it later aren't included;
        /// call <see cref="OutlineHandle.SetRenderers"/> to update them, or set <see cref="OutlineHandle.CollectRenderers"/>.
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
            if (outline != null && outlines.Remove(outline)) UpdateRunning();
        }

        // Statics survive play mode exits when domain reload is off, so start clean every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            outlines.Clear();
            visibleOutlines.Clear();
            alwaysDrawMask = false;
            Stop();
            isQuitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            width = DEFAULT_WIDTH;
            dashLength = DEFAULT_DASH_LENGTH;
            BeforeOutlines = null;
            AfterPostProcessing = true;
            TargetCamera = null;
            warnedAboutLimit = false;
        }

        private static void OnQuitting()
        {
            isQuitting = true;
            Stop();
        }

        private static void UpdateRunning()
        {
            if (alwaysDrawMask || outlines.Count > 0) Start();
            else Stop();
        }

        private static void Start()
        {
            // Objects that change their outlines while they're destroyed would leave it running in the editor after play mode.
            if (isRunning || isQuitting) return;

            var shader = Resources.Load<Shader>(SHADER_RESOURCE);
            if (!shader)
            {
                Debug.LogWarning("SelectionOutline: the outline shader is missing, outlines are off.");
                return;
            }

            material = CoreUtils.CreateEngineMaterial(shader);
            // Always before post processing, so the overlays get the same tonemapping as the objects under them.
            overlayPass = new OverlayPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            maskPass = new MaskPass();
            outlinePass = new OutlinePass();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            isRunning = true;
        }

        private static void Stop()
        {
            if (!isRunning) return;
            isRunning = false;

            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            maskPass.Dispose();
            overlayPass = null;
            maskPass = null;
            outlinePass = null;
            CoreUtils.Destroy(material);
            material = null;
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;
            if (camera != (TargetCamera ? TargetCamera : Camera.main)) return;
            if (!UniversalRenderPipeline.asset) return;

            var hasOutlines = CollectVisibleOutlines();
            // Collecting runs the game's code, which can remove the last outline.
            if (!isRunning || (!hasOutlines && !alwaysDrawMask)) return;

            var renderer = camera.GetUniversalAdditionalCameraData().scriptableRenderer;
            if (renderer == null) return;

            // URP only keeps the picture readable after post processing for passes on exactly this event. Passes on the same
            // event run in the order they're queued.
            var passEvent = AfterPostProcessing
                ? RenderPassEvent.AfterRenderingPostProcessing
                : RenderPassEvent.BeforeRenderingPostProcessing;
            maskPass.renderPassEvent = passEvent;
            outlinePass.renderPassEvent = passEvent;
            // First, so the lines are drawn over the overlays when they share an event.
            if (HasVisibleOverlay()) renderer.EnqueuePass(overlayPass);
            renderer.EnqueuePass(maskPass);
            RaiseBeforeOutlines(renderer, passEvent);
            if (hasOutlines && isRunning) renderer.EnqueuePass(outlinePass);
        }

        private static void RaiseBeforeOutlines(ScriptableRenderer renderer, RenderPassEvent passEvent)
        {
            try
            {
                BeforeOutlines?.Invoke(renderer, passEvent);
            }
            catch (Exception e)
            {
                // An exception here would take the camera's whole picture with it.
                Debug.LogException(e);
            }
        }

        private static bool HasVisibleOverlay()
        {
            foreach (var outline in visibleOutlines)
                if (outline.HasOverlay) return true;
            return false;
        }

        /// <summary>Picks the outlines to draw, their colors and their dashes. Returns false if there are none.</summary>
        private static bool CollectVisibleOutlines()
        {
            visibleOutlines.Clear();
            // Not a foreach, as preparing runs the game's code, which can add and remove outlines.
            for (var i = 0; i < outlines.Count; i++)
            {
                var outline = outlines[i];
                if (outline.Visible && outline.Color.a > 0f && outline.Prepare()) visibleOutlines.Add(outline);
            }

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
            {
                colors[i] = isLinear ? visibleOutlines[i].Color.linear : visibleOutlines[i].Color;
                dashed[i] = visibleOutlines[i].Dashed ? 1f : 0f;
            }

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

        /// <summary>Draws the objects that have an overlay once more, with the overlay's material.</summary>
        private class OverlayPass : ScriptableRenderPass
        {
            private readonly ProfilingSampler sampler = new("Espale Outline Overlay");

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                ref var cameraData = ref renderingData.cameraData;
                var color = cameraData.renderer.cameraColorTargetHandle;
                var depth = cameraData.renderer.cameraDepthTargetHandle;

                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                {
                    // URP thinks the camera's targets are still bound after a pass that changed them by itself, so bind them
                    // again. The screen has its own depth. The matrices must stay the ones that drew the objects, as the
                    // smallest difference would make the depth test fail in places.
                    if (depth == null || depth.nameID == BuiltinRenderTextureType.CameraTarget) CoreUtils.SetRenderTarget(cmd, color);
                    else CoreUtils.SetRenderTarget(cmd, color, depth);

                    cmd.SetGlobalFloat(pixelScaleId, GetTargetSize(ref cameraData).y / REFERENCE_HEIGHT);
                    foreach (var outline in visibleOutlines)
                    {
                        if (!outline.HasOverlay) continue;
                        cmd.SetGlobalFloat(overlayAmountId, outline.OverlayAmount);
                        outline.Draw(cmd, outline.Overlay, 0);
                    }
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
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

                    // URP doesn't know that the target changed, so a pass from BeforeOutlines would draw into the mask.
                    CoreUtils.SetRenderTarget(cmd, cameraData.renderer.cameraColorTargetHandle);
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
                    cmd.SetGlobalFloatArray(dashedId, dashed);
                    cmd.SetGlobalFloat(dashLengthId, dashLength);
                    cmd.SetGlobalFloat(pixelScaleId, size.y / REFERENCE_HEIGHT);
                    CoreUtils.SetRenderTarget(cmd, cameraData.renderer.cameraColorTargetHandle);
                    cmd.DrawProcedural(Matrix4x4.identity, material, OUTLINE_PASS, MeshTopology.Triangles, 3);
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
