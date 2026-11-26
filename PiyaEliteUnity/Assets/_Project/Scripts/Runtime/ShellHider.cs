using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>On a flat interior root: hides the tower's exterior shell of this flat on this floor while the interior is loaded.</summary>
    [ExecuteAlways]
    public sealed class ShellHider : MonoBehaviour
    {
        public string flatName;
        public int floor;
        GameObject hidden;

        public string ShellName => $"Shell_{flatName}_F{floor}";

        // Looking objects up while Unity is still activating this one trips an engine assertion, so the lookup is deferred:
        // to Start in play mode, to the next editor tick in edit mode.
        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.delayCall += DeferredHide;
#endif
        }

        void Start() { if (Application.isPlaying) Apply(true); }

        void OnDisable() { if (hidden != null) hidden.SetActive(true); }

#if UNITY_EDITOR
        void DeferredHide()
        {
            if (this == null || !isActiveAndEnabled || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded) return;
            Apply(true);
        }
#endif

        public void Apply(bool hide)
        {
            if (hidden == null) hidden = GameObject.Find(ShellName);
            if (hidden != null) hidden.SetActive(!hide);
        }
    }
}
