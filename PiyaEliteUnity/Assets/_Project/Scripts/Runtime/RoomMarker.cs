using System;
using System.Collections.Generic;
using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>On each Rooms/&lt;name&gt; object: identity and floor bounds of the room (local to the flat).</summary>
    public sealed class RoomMarker : MonoBehaviour
    {
        public string roomName, dimension;
        public Bounds localBounds;
        public bool balcony, wet, main, bedroom;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.15f, .3f, .85f, .6f);
            Gizmos.matrix = transform.parent ? transform.parent.localToWorldMatrix : Matrix4x4.identity;
            Gizmos.DrawWireCube(localBounds.center, localBounds.size);
        }
    }
}
