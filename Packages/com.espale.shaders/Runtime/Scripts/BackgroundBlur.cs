using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Espale.Shaders
{
    /// <summary>
    /// Blurs the camera's picture once per frame and shares it with every material that uses the
    /// <c>Espale/UI/Frosted Glass</c> shader. The cost doesn't grow with the number of glass panels.
    ///
    /// It needs no renderer feature or scene setup, and it only runs while something asks for it: add a
    /// <see cref="FrostedGlass"/> component to each glass graphic, or call <see cref="AddUser"/> and
    /// <see cref="RemoveUser"/> yourself.
    /// </summary>
    public static class BackgroundBlur
    {
        /// <summary>The highest value of <see cref="Iterations"/>.</summary>
        public const int MAX_ITERATIONS = 6;

        private const string SHADER_RESOURCE = "Espale Shaders/BackgroundBlur";

        private static readonly int textureId = Shader.PropertyToID("_EspaleBackgroundBlurTex");
        private static readonly int availableId = Shader.PropertyToID("_EspaleBackgroundBlurAvailable");

        private static readonly HashSet<object> users = new();
        private static int iterations = 4;
        private static float spread = 1.2f;

        private static Material material;
        private static BlurPass pass;
        private static bool isRunning;

        /// <summary>How many times the picture is shrunk and blurred, from 1 to <see cref="MAX_ITERATIONS"/>. More is blurrier. Default: 4.</summary>
        public static int Iterations
        {
            get => iterations;
            set => iterations = Mathf.Clamp(value, 1, MAX_ITERATIONS);
        }

        /// <summary>How far each blur step reaches, from 0.5 to 3. High values can show a grid pattern; raise <see cref="Iterations"/> first. Default: 1.2.</summary>
        public static float Spread
        {
            get => spread;
            set => spread = Mathf.Clamp(value, .5f, 3f);
        }

        /// <summary>Whether the glass shows the picture with post processing (bloom, vignette, color grading) applied. Default: true.</summary>
        public static bool IncludePostProcessing { get; set; } = true;

        /// <summary>Whether the blur currently runs, meaning that it has at least one user.</summary>
        public static bool IsRunning => isRunning;

        /// <summary>Keeps the blur running until <paramref name="user"/> is removed. Adding the same user twice has no extra effect.</summary>
        /// <param name="user">Any object that identifies the caller, usually <c>this</c>.</param>
        public static void AddUser(object user)
        {
            if (user == null) return;
            users.Add(user);
            Start();
        }

        /// <summary>Removes a user added with <see cref="AddUser"/>. The blur stops and frees its textures when no users are left.</summary>
        /// <param name="user">The object that was passed to <see cref="AddUser"/>.</param>
        public static void RemoveUser(object user)
        {
            if (user == null) return;
            if (users.Remove(user) && users.Count == 0) Stop();
        }

        // Statics survive play mode exits when domain reload is off, so start clean every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            users.Clear();
            Stop();
            iterations = 4;
            spread = 1.2f;
            IncludePostProcessing = true;
        }

        private static void Start()
        {
            if (isRunning) return;

            if (!material)
            {
                var shader = Resources.Load<Shader>(SHADER_RESOURCE);
                if (!shader)
                {
                    Debug.LogWarning("BackgroundBlur: the blur shader is missing, frosted glass falls back to flat panels.");
                    return;
                }
                material = CoreUtils.CreateEngineMaterial(shader);
            }

            pass = new BlurPass();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            Application.quitting += Stop;
            isRunning = true;
        }

        private static void Stop()
        {
            Shader.SetGlobalFloat(availableId, 0f);
            if (!isRunning) return;
            isRunning = false;

            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Application.quitting -= Stop;
            pass.Dispose();
            pass = null;
            CoreUtils.Destroy(material);
            material = null;
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            // Only cameras that draw the game to the screen.
            if (camera.cameraType != CameraType.Game || camera.targetTexture) return;

            var pipeline = UniversalRenderPipeline.asset;
            if (!pipeline) return;

            var cameraData = camera.GetUniversalAdditionalCameraData();
            if (cameraData.renderType != CameraRenderType.Base || cameraData.scriptableRenderer == null) return;

            // Without HDR and post processing URP can draw straight to the screen, which can't be read back. Asking for the
            // color texture stops that. It can cost an extra copy, so only ask when it's needed.
            var drawsToTexture = cameraData.renderPostProcessing || (pipeline.supportsHDR && camera.allowHDR);
            pass.ConfigureInput(drawsToTexture ? ScriptableRenderPassInput.None : ScriptableRenderPassInput.Color);

            pass.renderPassEvent = IncludePostProcessing
                ? RenderPassEvent.AfterRenderingPostProcessing
                : RenderPassEvent.BeforeRenderingPostProcessing;
            cameraData.scriptableRenderer.EnqueuePass(pass);
        }

        /// <summary>Dual Kawase blur: shrinks the picture step by step while blurring it, then grows it back to half size.</summary>
        private class BlurPass : ScriptableRenderPass
        {
            private const int DOWNSAMPLE_PASS = 0;
            private const int UPSAMPLE_PASS = 1;

            private static readonly int offsetId = Shader.PropertyToID("_EspaleBackgroundBlurOffset");

            private readonly ProfilingSampler sampler = new("Espale Background Blur");
            private readonly RTHandle[] levels = new RTHandle[MAX_ITERATIONS];
            private readonly string[] levelNames = new string[MAX_ITERATIONS];

            public BlurPass()
            {
                for (var i = 0; i < MAX_ITERATIONS; i++) levelNames[i] = $"_EspaleBackgroundBlur{i}";
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                var descriptor = renderingData.cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                descriptor.useMipMap = false;

                for (var i = 0; i < iterations; i++)
                {
                    descriptor.width = Mathf.Max(1, descriptor.width / 2);
                    descriptor.height = Mathf.Max(1, descriptor.height / 2);
                    RenderingUtils.ReAllocateIfNeeded(ref levels[i], descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: levelNames[i]);
                }
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var source = renderingData.cameraData.renderer.cameraColorTargetHandle;
                if (!material || levels[iterations - 1] == null || source == null || source.rt == null) return;

                var cmd = CommandBufferPool.Get();
                using (new ProfilingScope(cmd, sampler))
                {
                    for (var i = 0; i < iterations; i++)
                    {
                        Blit(cmd, source, levels[i], DOWNSAMPLE_PASS);
                        source = levels[i];
                    }

                    for (var i = iterations - 2; i >= 0; i--)
                    {
                        Blit(cmd, source, levels[i], UPSAMPLE_PASS);
                        source = levels[i];
                    }

                    cmd.SetGlobalTexture(textureId, levels[0]);
                    cmd.SetGlobalFloat(availableId, 1f);
                }

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            private static void Blit(CommandBuffer cmd, RTHandle from, RTHandle to, int shaderPass)
            {
                // Half a pixel of the target, times the spread.
                cmd.SetGlobalVector(offsetId, new Vector4(.5f * spread / to.rt.width, .5f * spread / to.rt.height, 0f, 0f));
                Blitter.BlitCameraTexture(cmd, from, to, material, shaderPass);
            }

            public void Dispose()
            {
                for (var i = 0; i < MAX_ITERATIONS; i++)
                {
                    levels[i]?.Release();
                    levels[i] = null;
                }
            }
        }
    }
}
