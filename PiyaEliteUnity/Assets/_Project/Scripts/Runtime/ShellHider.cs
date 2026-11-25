using System;
using System.Collections.Generic;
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

        void OnEnable() { Apply(true); }
        void OnDisable() { Apply(false); }

        public void Apply(bool hide)
        {
            if (hidden == null) hidden = GameObject.Find(ShellName);
            if (hidden != null) hidden.SetActive(!hide);
        }
    }
}
