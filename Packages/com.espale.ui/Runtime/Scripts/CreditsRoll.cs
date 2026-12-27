using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Espale.UI
{
    /// <summary>
    /// Rolls the credits up from the bottom of the screen. The credits are regular objects under the content, so edit them in
    /// the scene or the prefab. Holding the pointer down speeds the roll up. For other inputs, set <see cref="SpeedUp"/> and
    /// call <see cref="Skip"/> from your own input code.
    /// </summary>
    public class CreditsRoll : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("What rolls. Must be anchored to the top of its parent, with a height that fits its children.")]
        [SerializeField] private RectTransform content;

        [Header("Speed")]
        [Tooltip("Canvas units per second.")]
        [SerializeField, Min(0f)] private float speed = 90f;
        [Tooltip("How many times faster the credits roll while they are sped up.")]
        [SerializeField, Min(1f)] private float speedUpMultiplier = 5f;
        [Tooltip("How long it takes to reach the faster speed and to come back, in seconds.")]
        [SerializeField, Min(0f)] private float speedChangeDuration = .3f;

        [Header("Flow")]
        [Tooltip("How long to wait before the credits start rolling, in seconds.")]
        [SerializeField, Min(0f)] private float startDelay = .5f;
        [Tooltip("How long to wait after the last credits leave the screen, in seconds.")]
        [SerializeField, Min(0f)] private float endDelay = 1f;
        [Tooltip("Optional, the scene to open with the LoadingScreen when the credits are over. Leave it empty to only use the" +
                 " event below, for example to open the scene with your own loader.")]
        [SerializeField] private string nextSceneName;

        /// <summary>
        /// Invoked once when the credits are over or skipped.
        /// </summary>
        public UnityEvent onFinish = new ();

        private float currentSpeed;
        private bool isPointerDown;
        private bool isRolling;
        private bool isFinished;

        /// <summary>
        /// Set to <c>true</c> while the player holds the button that speeds the credits up.
        /// </summary>
        public bool SpeedUp { get; set; }

        private void OnEnable()
        {
            isPointerDown = false;
            isRolling = false;
            isFinished = false;
            StartCoroutine(Roll());
        }

        private IEnumerator Roll()
        {
            // Start right below the screen. The size of the canvas and the content is only final after the first frame.
            PlaceBelowScreen();
            yield return null;
            PlaceBelowScreen();

            while (LoadingScreen.IsLoading) yield return null;
            yield return new WaitForSecondsRealtime(startDelay);

            currentSpeed = speed;
            isRolling = true;
            // The content hangs from the top of the screen, so it's out once it moves up by its own height.
            while (content.anchoredPosition.y < content.rect.height) yield return null;
            isRolling = false;

            yield return new WaitForSecondsRealtime(endDelay);
            Finish();
        }

        private void Update()
        {
            if (!isRolling) return;

            var fastSpeed = speed * speedUpMultiplier;
            var targetSpeed = SpeedUp || isPointerDown ? fastSpeed : speed;
            var maxSpeedChange = speedChangeDuration > 0f
                ? (fastSpeed - speed) / speedChangeDuration * Time.unscaledDeltaTime
                : float.MaxValue;

            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, maxSpeedChange);
            SetContentHeight(content.anchoredPosition.y + currentSpeed * Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Ends the credits right away.
        /// </summary>
        public void Skip()
        {
            // The loading screen ignores a new scene while it's still opening this one.
            if (!isActiveAndEnabled || LoadingScreen.IsLoading) return;

            StopAllCoroutines();
            isRolling = false;
            Finish();
        }

        private void Finish()
        {
            if (isFinished) return;
            isFinished = true;

            onFinish.Invoke();
            if (!string.IsNullOrEmpty(nextSceneName)) LoadingScreen.Load(nextSceneName);
        }

        private void PlaceBelowScreen() => SetContentHeight(-((RectTransform) content.parent).rect.height);

        private void SetContentHeight(float height)
            => content.anchoredPosition = new Vector2(content.anchoredPosition.x, height);

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData) => isPointerDown = true;
        void IPointerUpHandler.OnPointerUp(PointerEventData eventData) => isPointerDown = false;
    }
}
