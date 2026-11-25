using System;
using System.Collections.Generic;
using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>Where a light belongs (Phase 2 turns anchors into baked / mixed / realtime lights per quality tier).</summary>
    public sealed class LightAnchor : MonoBehaviour
    {
        public string kind;           // Downlight, Cove, Chandelier, Pendant, Lamp, Diya, Mirror, UnderCabinet, Street
        public string room;
        public Color color = Color.white;
        public float range = 3f;
        public float length;          // cove / strip lights (metres)

        void OnDrawGizmos()
        {
            Gizmos.color = color;
            if (length > 0) Gizmos.DrawLine(transform.position - transform.right * length / 2, transform.position + transform.right * length / 2);
            else Gizmos.DrawWireSphere(transform.position, .08f);
        }
    }
}
