// Scene-graph node mirroring THREE.Object3D (position, rotation, scale, children) so index.html's code ports line by line.
using System.Collections.Generic;
using PiyaElite.Core.Math3;

namespace PiyaElite.Core.Geometry
{
    public enum NodeKind
    {
        /// <summary>Merged into its combine group's mesh; static, lightmapped.</summary>
        Static,
        /// <summary>Own GameObject, static (e.g. a chandelier we may swap for a model later).</summary>
        Keep,
        /// <summary>Own GameObject, moves at runtime (curtains, lift doors, person, diya flame); lit by probes.</summary>
        Dynamic
    }

    public enum GiMode { Lightmaps, Probes }

    public sealed class Node
    {
        public string Name;
        public V3 Pos = V3.Zero;
        public Q4 Rot = Q4.Identity;
        public V3 Scale = V3.One;
        public MeshData Mesh;
        public string[] Mats;                 // one material key per mesh slot
        public readonly List<Node> Children = new List<Node>();
        public string Combine;                // combine-group name for this subtree (inherits when null)
        public NodeKind Kind = NodeKind.Static;
        public string Tag;                    // runtime role: Curtain, Diya, Person, LiftCar, LiftDoors, Chandelier, ...
        public GiMode? Gi;                    // inherits when null (default Lightmaps)
        public bool? Collider;                // inherits when null (default false)
        public bool? CastShadows;             // inherits when null (default true)
        public bool? ShadowOnly;              // inherits when null: rendered only into shadow maps / colliders (wall cores)
        public bool Visible = true;
        public Dictionary<string, string> Meta;

        public Node(string name = null) { Name = name; }

        public Node Add(Node c) { if (c != null) Children.Add(c); return c; }

        public Node At(double x, double y, double z) { Pos = new V3(x, y, z); return this; }
        public Node At(V3 p) { Pos = p; return this; }
        public Node RotY(double ry) { Rot = Q4.Yaw(ry); return this; }
        public Node RotXYZ(double rx, double ry, double rz) { Rot = Q4.Euler(rx, ry, rz); return this; }
        public Node Scaled(double x, double y, double z) { Scale = new V3(x, y, z); return this; }
        public Node WithTag(string tag) { Tag = tag; return this; }
        public Node AsKind(NodeKind k) { Kind = k; return this; }
        public Node InGroup(string combine) { Combine = combine; return this; }
        public Node NoShadows() { CastShadows = false; return this; }
        public Node AsShadowOnly() { ShadowOnly = true; return this; }
        public Node ProbeLit() { Gi = GiMode.Probes; return this; }
        public Node WithCollider() { Collider = true; return this; }
        public Node SetMeta(string k, string v) { (Meta ??= new Dictionary<string, string>())[k] = v; return this; }

        /// <summary>Mesh node with one material for all slots.</summary>
        public static Node Of(MeshData mesh, string mat, string name = null) => new Node(name) { Mesh = mesh, Mats = new[] { mat } };
        public static Node Of(MeshData mesh, string[] mats, string name = null) => new Node(name) { Mesh = mesh, Mats = mats };

        public M4 Local => M4.TRS(Pos, Rot, Scale);
    }
}
