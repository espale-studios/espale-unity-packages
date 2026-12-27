using UnityEngine;
using UnityEngine.SceneManagement;

namespace Espale.Utilities
{
	/// <summary>
	/// Base class for <c>MonoBehaviour</c>s that should exist only once and survive scene loads. The first instance is kept,
	/// later ones destroy themselves.
	/// </summary>
	public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
	{
		protected static T instance;

		/// <summary>
		/// Whether this object is the active instance. It's <c>false</c> on a duplicate, which still runs the rest of its
		/// <c>Awake</c> and its <c>OnDestroy</c> before it's gone.
		/// </summary>
		protected bool IsActiveInstance => ReferenceEquals(instance, this);

		/// <summary>
		/// Makes this object the active instance, or destroys it if there already is one. Call <c>base.Awake()</c> first when
		/// overriding it, then return if <see cref="IsActiveInstance"/> is <c>false</c>.
		/// </summary>
		protected virtual void Awake()
		{
			if (instance)
			{
				BetterDebug.LogWarning($"Found a duplicate singleton ({gameObject.name}), destroying the duplicate.");
				Destroy(gameObject);
				return;
			}

			instance = this as T;
			DontDestroyOnLoad(gameObject);
			
			OnSceneChange(SceneManager.GetActiveScene(), SceneManager.GetActiveScene());
		}

		protected void OnEnable() => SceneManager.activeSceneChanged += OnSceneChange;
		protected void OnDisable() => SceneManager.activeSceneChanged -= OnSceneChange;
		
		/// <summary>
		/// Calls <see cref="OnInstanceDestroyed"/> if this object is the active instance. Put the cleanup there instead of
		/// overriding this, so that a duplicate can't clear what the active instance still uses.
		/// </summary>
		protected virtual void OnDestroy()
		{
			if (!IsActiveInstance) return;

			OnInstanceDestroyed();
			instance = null;
		}

		/// <summary>
		/// Called when the active instance is destroyed, never for a duplicate. Useful for clearing static or shared state.
		/// </summary>
		protected virtual void OnInstanceDestroyed() { }

		/// <summary>
		/// Called when the scene changes, useful for updating scene references as they will be lost
		/// when the active scene changes.
		/// </summary>
		/// <param name="current">The current scene (old)</param>
		/// <param name="next">The next scene (new)</param>
		protected virtual void OnSceneChange(Scene current, Scene next) { }

		/// <summary>
		/// Returns the instance of the Singleton, if it doesn't exist, creates a new one using <c>Resources.Load</c>
		/// with the <c>prefabResourceName</c> parameter.
		/// </summary>
		/// <returns>Active instance</returns>
		protected static T GetInstance()
		{
			if (!instance)
				BetterDebug.LogError($"There is no instance of {typeof(T).Name}");
			
			return instance;
		}
	}
}
