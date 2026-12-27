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
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        private const string CUSTOM_PREFAB_NAME = "Custom Loading Screen";
        private const string DEFAULT_PREFAB_NAME = "Espale Loading Screen";

        [Header("References")]
        [SerializeField] private Canvas canvas;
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

        /// <summary>
        /// Whether a scene is being loaded, from the start of the fade in to the end of the fade out.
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

        private void Awake()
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

        private void OnDestroy()
        {
            if (instance != this) return;

            instance = null;
            IsLoading = false;
        }

        private void Update()
        {
            if (spinner && canvas.enabled)
                spinner.Rotate(0f, 0f, -spinSpeed * Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Loads the scene with the given name behind the loading screen. Does nothing if a scene is already being loaded.
        /// </summary>
        /// <param name="sceneName">Name or path of the scene, it must be in the Build Settings.</param>
        public static void Load(string sceneName) => Load(() => SceneManager.LoadSceneAsync(sceneName));

        /// <summary>
        /// Loads the scene with the given build index behind the loading screen. Does nothing if a scene is already being
        /// loaded.
        /// </summary>
        /// <param name="sceneBuildIndex">Index of the scene in the Build Settings.</param>
        public static void Load(int sceneBuildIndex) => Load(() => SceneManager.LoadSceneAsync(sceneBuildIndex));

        private static void Load(Func<AsyncOperation> startLoading)
        {
            if (IsLoading) return;
            if (!instance) CreateInstance();
            if (!instance) return;

            IsLoading = true;
            instance.StartCoroutine(instance.LoadRoutine(startLoading));
        }

        private static void CreateInstance()
        {
            var prefab = Resources.Load<LoadingScreen>(CUSTOM_PREFAB_NAME);
            if (!prefab) prefab = Resources.Load<LoadingScreen>(DEFAULT_PREFAB_NAME);

            if (prefab) Instantiate(prefab).name = prefab.name;
            else Debug.LogError($"The {DEFAULT_PREFAB_NAME} prefab is missing from the Resources folder.");
        }

        private IEnumerator LoadRoutine(Func<AsyncOperation> startLoading)
        {
            yield return Fade(0f, 1f);

            // Let a fully covered frame render before the loading starts.
            yield return null;

            // Unity logs an error and returns null if there is no such scene.
            var operation = startLoading();
            if (operation != null)
            {
                while (!operation.isDone) yield return null;
                for (var i = 0; i < settleFrames; i++) yield return null;
            }

            yield return Fade(1f, 0f);
            IsLoading = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (var time = 0f; time < fadeDuration; time += Time.unscaledDeltaTime)
            {
                SetVisibility(Mathf.Lerp(from, to, time / fadeDuration));
                yield return null;
            }

            SetVisibility(to);
        }

        private void SetVisibility(float visibility)
        {
            canvasGroup.alpha = visibility;
            // Block the clicks during the fade in too, so that nothing in the old scene gets pressed.
            canvasGroup.blocksRaycasts = IsLoading;
            canvas.enabled = IsLoading || visibility > 0f;

            OnFadeChange?.Invoke(visibility);
        }
    }
}
