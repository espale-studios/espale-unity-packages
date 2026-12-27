using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Espale.Utilities
{
    /// <summary>
    /// Remembers a button press for a short time. If the action can't happen when the button is pressed (such as a jump just
    /// before landing), it's tried again every frame until it succeeds or the time runs out.
    /// <para>Use it as a serialized field, connect it to a button once, and call <see cref="CheckForBuffer"/> every
    /// <c>Update</c>. Call <see cref="Disconnect"/> when its owner is disabled or destroyed.</para>
    /// </summary>
    [Serializable]
    public class BufferedAction
    {
        [Tooltip("How long a press is remembered, in seconds. 0 only tries the action when the button is pressed.")]
        [SerializeField, Min(0f)] private float bufferDuration = .15f;
        [Tooltip("If set to true, slow motion and pausing don't make the buffer last longer.")]
        [SerializeField] private bool useUnscaledTime = false;

        private Func<bool> action;
        private UnityEvent triggerEvent;
        private InputAction inputAction;
        private float pressTime;

        /// <summary>
        /// How long a press is remembered, in seconds.
        /// </summary>
        public float BufferDuration
        {
            get => bufferDuration;
            set => bufferDuration = Mathf.Max(0f, value);
        }

        /// <summary>
        /// If set to <c>true</c>, the buffer uses unscaled time, so slow motion and pausing don't make it last longer.
        /// </summary>
        public bool UseUnscaledTime
        {
            get => useUnscaledTime;
            set
            {
                if (useUnscaledTime == value) return;
                // The two clocks can't be compared with each other.
                Cancel();
                useUnscaledTime = value;
            }
        }

        /// <summary>
        /// Whether a press is waiting for the action to succeed.
        /// </summary>
        public bool IsBuffered { get; private set; }

        private float CurrentTime => useUnscaledTime ? Time.unscaledTime : Time.time;

        /// <summary>
        /// Creates a buffer with the default duration.
        /// </summary>
        public BufferedAction() { }

        /// <summary>
        /// Creates a buffer with the given duration.
        /// </summary>
        /// <param name="bufferDuration">How long a press is remembered, in seconds.</param>
        /// <param name="useUnscaledTime">Whether the buffer ignores <c>Time.timeScale</c>.</param>
        public BufferedAction(float bufferDuration, bool useUnscaledTime = false)
        {
            BufferDuration = bufferDuration;
            this.useUnscaledTime = useUnscaledTime;
        }

        /// <summary>
        /// Sets the action without connecting it to a button. Call <see cref="Press"/> when the button is pressed.
        /// Disconnects the previous button, if there is any.
        /// </summary>
        /// <param name="action">The action to try, returns whether it happened.</param>
        public void Connect(Func<bool> action)
        {
            Disconnect();
            this.action = action ?? throw new ArgumentNullException(nameof(action));
        }

        /// <summary>
        /// Tries the action each time the event is invoked. Disconnects the previous button, if there is any.
        /// </summary>
        /// <param name="trigger">The event invoked when the button is pressed.</param>
        /// <param name="action">The action to try, returns whether it happened.</param>
        public void Connect(UnityEvent trigger, Func<bool> action)
        {
            if (trigger == null) throw new ArgumentNullException(nameof(trigger));

            Connect(action);
            triggerEvent = trigger;
            triggerEvent.AddListener(Press);
        }

        /// <summary>
        /// Tries the action each time the input action is performed. Disconnects the previous button, if there is any. The
        /// input action must be enabled separately.
        /// </summary>
        /// <param name="trigger">The input action of the button.</param>
        /// <param name="action">The action to try, returns whether it happened.</param>
        public void Connect(InputAction trigger, Func<bool> action)
        {
            if (trigger == null) throw new ArgumentNullException(nameof(trigger));

            Connect(action);
            inputAction = trigger;
            inputAction.performed += OnPerformed;
        }

        /// <summary>
        /// Stops listening to the button and forgets the current press. Safe to call when nothing is connected.
        /// </summary>
        public void Disconnect()
        {
            triggerEvent?.RemoveListener(Press);
            if (inputAction != null) inputAction.performed -= OnPerformed;

            triggerEvent = null;
            inputAction = null;
            action = null;
            Cancel();
        }

        /// <summary>
        /// Tries the action now, and remembers the press if it doesn't happen. Called by the connected button.
        /// </summary>
        public void Press()
        {
            if (action == null) return;

            // Set before the action runs, so that the action can call Cancel.
            pressTime = CurrentTime;
            IsBuffered = true;
            if (action()) IsBuffered = false;
        }

        /// <summary>
        /// Tries the action again if there is a remembered press. Call it every <c>Update</c>.
        /// </summary>
        /// <returns><c>true</c> if the action happened during this call.</returns>
        public bool CheckForBuffer()
        {
            if (!IsBuffered) return false;

            if (action == null || CurrentTime - pressTime > bufferDuration)
            {
                IsBuffered = false;
                return false;
            }

            if (!action()) return false;

            IsBuffered = false;
            return true;
        }

        /// <summary>
        /// Forgets the current press, if there is any.
        /// </summary>
        public void Cancel() => IsBuffered = false;

        private void OnPerformed(InputAction.CallbackContext context) => Press();
    }
}
