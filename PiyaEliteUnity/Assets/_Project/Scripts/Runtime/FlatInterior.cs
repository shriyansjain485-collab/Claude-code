using System;
using System.Collections.Generic;
using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>Root component of a generated flat interior prefab.</summary>
    public sealed class FlatInterior : MonoBehaviour
    {
        public FlatRuntimeData data;
        public int floor;
        [Tooltip("Tower-frame origin of this flat on floor 0 (metres); the floor height is added on top.")]
        public Vector3 planOrigin;
        public float floorToFloor = 9.84f * FlatRuntimeData.FeetToMetres;
        public float plinth = 2f * FlatRuntimeData.FeetToMetres;

        /// <summary>Moves the interior to another valid floor (the lift ride and captions follow in Phase 3).</summary>
        public void SetFloor(int newFloor)
        {
            floor = newFloor;
            transform.position = planOrigin + Vector3.up * (newFloor * floorToFloor + plinth);
            var hider = GetComponent<ShellHider>();
            if (hider != null) { hider.Apply(false); hider.floor = newFloor; hider.Apply(true); }
        }
    }
}
