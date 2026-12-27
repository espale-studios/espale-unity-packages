using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Espale.UI
{
    /// <summary>
    /// Loads scenes behind a fade. No scene needs any setup: the first <c>Load</c> creates the screen from a prefab in
    /// <c>Resources</c> and it's kept between scenes. To change how it looks, make a variant of the
    /// <c>Espale Loading Screen</c> prefab, name it <c>Custom Loading Screen</c> and put it in a <c>Resources</c> folder.
    /// <para>Everything runs on unscaled time, so it also works while the game is paused.</para>
    /// <para>To change what it does, make a subclass, override the steps you need and put it on the
    /// <c>Custom Loading Screen</c> prefab. The steps always run in the same order: <see cref="OnBegin"/>,
    /// <see cref="Cover"/>, <see cref="LoadScene"/>, <see cref="WaitUntilReady"/>, <see cref="Uncover"/> and
    /// <see cref="OnEnd"/>.</para>
    /// </summary>
    /// <remarks>
    /// Unity can't serialize a field with the same name in a class and its base class, so a subclass can't have fields named
    /// <c>canvas</c>, <c>canvasGroup</c>, <c>spinner</c>, <c>fadeDuration</c>, <c>spinSpeed</c> or <c>settleFrames</c>.
    /// </remarks>
    public class LoadingScreen : MonoBehaviour
    {
        private const string CUSTOM_PREFAB_NAME = "Custom Loading Screen";
        private const string DEFAULT_PREFAB_NAME = "Espale Loading Screen";

        [Header("References")]
        [Tooltip("Optional, only on while the screen is visible.")]
        [SerializeField] private Canvas canvas;
        [Tooltip("Optional, fades the screen and blocks the clicks.")]
        [SerializeField] private CanvasGroup canvasGroup;
        [Tooltip("Optional, turns while the screen is visible.")]
        [SerializeField] private RectTransform spinner;

        [Header("Behaviour")]
        [Tooltip("Duration of the fade in and the fade out, in seconds.")]
        [SerializeField, Min(0f)] private float fadeDuration = .3f;
        [Tooltip("Degrees per second, clockwise.")]
        [SerializeField] private float spinSpeed = 360f;
        [Tooltip("Frames to wait after the new scene opens, so that the slow first frames stay hidden.")]
        [SerializeField, Min(0)] private int settleFrames = 2;

        private static LoadingScreen instance;

        private bool hasStarted;
        private bool isWaitingToCoverStart;

        /// <summary>
        /// Whether the screen is at work, from the call to <c>Load</c> or <see cref="CoverStart"/> until the scene is fully
        /// visible.
        /// </summary>
        public static bool IsLoading { get; private set; }

        /// <summary>
        /// Invoked every time the visibility of the screen changes, from 0 (hidden) to 1 (covers everything). Useful for
        /// fading the music together with the screen.
        /// </summary>
        public static event Action<float> OnFadeChange;

        // Statics are kept between play modes when domain reload is turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            IsLoading = false;
            OnFadeChange = null;
        }

        /// <summary>
        /// Keeps the screen between scenes and hides it. Call <c>base.Awake()</c> when overriding it.
        /// </summary>
        protected virtual void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            SetVisibility(0f);
        }

        /// <summary>
        /// Covers the first scene if <see cref="CoverStart"/> was called, before its first frame is drawn. Call
        /// <c>base.Start()</c> when overriding it.
        /// </summary>
        protected virtual void Start()
        {
            hasStarted = true;
            if (isWaitingToCoverStart) TryCoverStart();
        }

        /// <summary>
        /// Call <c>base.OnDestroy()</c> when overriding it.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (instance != this) return;

            instance = null;
            IsLoading = false;
        }

        /// <summary>
        /// Turns the spinner while the screen is visible.
        /// </summary>
        protected virtual void Update()
        {
            if (spinner && (canvas ? canvas.enabled : IsLoading))
                spinner.Rotate(0f, 0f, -spinSpeed * Time.unscaledDeltaTime);
        }

        #region Static API

        /// <summary>
        /// Loads the scene with the given name behind the loading screen. Does nothing if a scene is already being loaded.
        /// </summary>
        /// <param name="sceneName">Name or path of the scene, it must be in the Build Settings.</param>
        public static void Load(string sceneName) => Load(sceneName, null);

        /// <summary>
        /// Loads the scene with the given name behind the loading screen, and calls <paramref name="onCovered"/> in between.
        /// Does nothing if a scene is already being loaded.
        /// </summary>
        /// <param name="sceneName">Name or path of the scene, it must be in the Build Settings.</param>
        /// <param name="onCovered">
        /// Called once the screen covers everything, while the old scene is still whole, for example to save the game. If it
        /// throws an exception, the exception is logged, the scene isn't loaded and the old scene is shown again.
        /// </param>
        public static void Load(string sceneName, Action onCovered)
        {
            if (IsLoading) return;
            // The second check is for paths, the first one also finds the scenes of asset bundles.
            if (!Application.CanStreamedLevelBeLoaded(sceneName) && SceneUtility.GetBuildIndexByScenePath(sceneName) < 0)
            {
                Debug.LogError($"The scene \"{sceneName}\" can't be loaded, add it to the Build Settings.");
                return;
            }

            StartLoading(sceneName, onCovered);
        }

        /// <summary>
        /// Loads the scene with the given build index behind the loading screen. Does nothing if a scene is already being
        /// loaded.
        /// </summary>
        /// <param name="sceneBuildIndex">Index of the scene in the Build Settings.</param>
        public static void Load(int sceneBuildIndex) => Load(sceneBuildIndex, null);

        /// <summary>
        /// Loads the scene with the given build index behind the loading screen, and calls <paramref name="onCovered"/> in
        /// between. Does nothing if a scene is already being loaded.
        /// </summary>
        /// <param name="sceneBuildIndex">Index of the scene in the Build Settings.</param>
        /// <param name="onCovered">
        /// Called once the screen covers everything, while the old scene is still whole, for example to save the game. If it
        /// throws an exception, the exception is logged, the scene isn't loaded and the old scene is shown again.
        /// </param>
        public static void Load(int sceneBuildIndex, Action onCovered)
        {
            if (IsLoading) return;

            var path = SceneUtility.GetScenePathByBuildIndex(sceneBuildIndex);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError($"There is no scene with the index {sceneBuildIndex} in the Build Settings.");
                return;
            }

            StartLoading(path, onCovered);
        }

        /// <summary>
        /// Covers the game's first scene from its first frame until <see cref="WaitUntilReady"/> is over. Nothing calls it by
        /// itself. Call it from a method of your own with <c>[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]</c>.
        /// </summary>
        /// <remarks>
        /// <see cref="IsLoading"/> is <c>true</c> from here on, so a <c>Load</c> is ignored until the first scene is visible.
        /// Don't use it if your first scene only opens another one.
        /// </remarks>
        public static void CoverStart()
        {
            if (IsLoading || !FindOrCreateInstance()) return;

            IsLoading = true;
            // A new instance does this in its Start, once the first scene is known.
            if (instance.hasStarted) instance.TryCoverStart();
            else instance.isWaitingToCoverStart = true;
        }

        #endregion

        #region Flow

        private static void StartLoading(string sceneNameOrPath, Action onCovered)
        {
            if (!FindOrCreateInstance()) return;

            IsLoading = true;
            instance.StartCoroutine(instance.LoadRoutine(sceneNameOrPath, onCovered));
        }

        private static bool FindOrCreateInstance()
        {
            if (instance) return true;

            var prefab = Resources.Load<LoadingScreen>(CUSTOM_PREFAB_NAME);
            if (!prefab) prefab = Resources.Load<LoadingScreen>(DEFAULT_PREFAB_NAME);

            if (prefab) Instantiate(prefab).name = prefab.name;
            else Debug.LogError($"The {DEFAULT_PREFAB_NAME} prefab is missing from the Resources folder.");

            return instance;
        }

        private IEnumerator LoadRoutine(string sceneNameOrPath, Action onCovered)
        {
            Begin();
            yield return Cover();

            // Let a fully covered frame render before the loading starts.
            yield return null;

            if (TryInvoke(onCovered))
            {
                yield return LoadScene(sceneNameOrPath);
                yield return WaitUntilReady();
            }

            yield return Uncover();
            End();
        }

        private void TryCoverStart()
        {
            isWaitingToCoverStart = false;
            if (ShouldCoverStart()) StartCoroutine(CoverStartRoutine());
            else IsLoading = false;
        }

        private IEnumerator CoverStartRoutine()
        {
            Begin();
            CoverInstantly();
            yield return WaitUntilReady();
            yield return UncoverStart();
            End();
        }

        private void Begin()
        {
            SetCanvasActive(true);
            OnBegin();
        }

        private void End()
        {
            try
            {
                OnEnd();
            }
            finally
            {
                IsLoading = false;
                SetCanvasActive(false);
            }
        }

        // Clicks are blocked during the whole flow, so that nothing in the old scene gets pressed during the fade in.
        private void SetCanvasActive(bool isActive)
        {
            if (canvas) canvas.enabled = isActive;
            if (canvasGroup) canvasGroup.blocksRaycasts = isActive;
        }

        private bool TryInvoke(Action onCovered)
        {
            try
            {
                onCovered?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                return false;
            }
        }

        #endregion

        #region Steps

        /// <summary>
        /// Called when the screen starts to work, in the same frame as <c>Load</c>. With <see cref="CoverStart"/>, it's called
        /// before the first frame. The canvas is already on. Does nothing by default.
        /// </summary>
        protected virtual void OnBegin() { }

        /// <summary>
        /// Covers the old scene. It must be fully covered when this ends. Fades in by default.
        /// </summary>
        protected virtual IEnumerator Cover() => Fade(0f, 1f);

        /// <summary>
        /// Loads the scene while the screen covers everything. It must be open when this ends. Uses
        /// <c>SceneManager.LoadSceneAsync</c> by default.
        /// </summary>
        /// <param name="sceneNameOrPath">Name or path of the scene, <c>SceneManager</c> takes both.</param>
        protected virtual IEnumerator LoadScene(string sceneNameOrPath)
        {
            // Unity logs an error and returns null if it can't load the scene.
            var operation = SceneManager.LoadSceneAsync(sceneNameOrPath);
            while (operation is { isDone: false }) yield return null;
        }

        /// <summary>
        /// Keeps the new scene covered until it's ready to be seen. Waits for the settle frames by default.
        /// </summary>
        protected virtual IEnumerator WaitUntilReady()
        {
            for (var i = 0; i < settleFrames; i++) yield return null;
        }

        /// <summary>
        /// Shows the scene again. Also used when the scene wasn't loaded, because <c>onCovered</c> failed. Fades out by default.
        /// </summary>
        protected virtual IEnumerator Uncover() => Fade(1f, 0f);

        /// <summary>
        /// Called when the scene is fully visible, right before <see cref="IsLoading"/> turns <c>false</c> and the canvas is
        /// turned off. Does nothing by default.
        /// </summary>
        protected virtual void OnEnd() { }

        /// <summary>
        /// Whether <see cref="CoverStart"/> covers the active scene. By default, only a scene that is in the Build Settings.
        /// </summary>
        protected virtual bool ShouldCoverStart() => SceneManager.GetActiveScene().buildIndex >= 0;

        /// <summary>
        /// Covers everything at once, for <see cref="CoverStart"/>.
        /// </summary>
        protected virtual void CoverInstantly() => SetVisibility(1f);

        /// <summary>
        /// Shows the first scene, for <see cref="CoverStart"/>. Same as <see cref="Uncover"/> by default.
        /// </summary>
        protected virtual IEnumerator UncoverStart() => Uncover();

        /// <summary>
        /// Seconds that the default fades move on by each frame. Limit it to keep a long frame from skipping most of a fade.
        /// </summary>
        protected virtual float DeltaTime => Time.unscaledDeltaTime;

        #endregion

        private IEnumerator Fade(float from, float to)
        {
            for (var time = 0f; time < fadeDuration; time += DeltaTime)
            {
                SetVisibility(Mathf.Lerp(from, to, time / fadeDuration));
                yield return null;
            }

            SetVisibility(to);
        }

        /// <summary>
        /// Sets the alpha of the canvas group, if there is one, and invokes <see cref="OnFadeChange"/>.
        /// </summary>
        /// <param name="visibility">From 0 (hidden) to 1 (covers everything).</param>
        protected void SetVisibility(float visibility)
        {
            SetCanvasActive(IsLoading || visibility > 0f);
            if (canvasGroup)
            {
                canvasGroup.alpha = visibility;
                canvasGroup.blocksRaycasts = IsLoading;
            }

            InvokeFadeChange(visibility);
        }

        /// <summary>
        /// Invokes <see cref="OnFadeChange"/>, for a transition of your own that doesn't use <see cref="SetVisibility"/>.
        /// </summary>
        /// <param name="visibility">From 0 (hidden) to 1 (covers everything).</param>
        protected static void InvokeFadeChange(float visibility) => OnFadeChange?.Invoke(visibility);
    }
}
