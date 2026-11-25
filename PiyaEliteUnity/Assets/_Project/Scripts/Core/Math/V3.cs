// Small double-precision math types for the build layer (no Unity dependency).
// Build space ("three space") matches index.html: feet, right-handed, Y up, plan x -> +X, plan y -> +Z.
using System;

namespace PiyaElite.Core.Math3
{
    public struct V3
    {
        public double x, y, z;
        public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static readonly V3 Zero = new V3(0, 0, 0);
        public static readonly V3 One = new V3(1, 1, 1);
        public static readonly V3 Up = new V3(0, 1, 0);
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 operator -(V3 a) => new V3(-a.x, -a.y, -a.z);
        public static V3 operator *(V3 a, double k) => new V3(a.x * k, a.y * k, a.z * k);
        public static V3 operator *(double k, V3 a) => new V3(a.x * k, a.y * k, a.z * k);
        public static V3 operator /(V3 a, double k) => new V3(a.x / k, a.y / k, a.z / k);
        public static V3 Mul(V3 a, V3 b) => new V3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static double Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public double Length => Math.Sqrt(x * x + y * y + z * z);
        public V3 Normalized { get { double l = Length; return l > 1e-12 ? this / l : new V3(0, 1, 0); } }
        public static V3 Lerp(V3 a, V3 b, double t) => a + (b - a) * t;
        public double this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : z;
            set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; }
        }
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###})";
    }

    public struct V2
    {
        public double x, y;
        public V2(double x, double y) { this.x = x; this.y = y; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
        public static V2 operator *(V2 a, double k) => new V2(a.x * k, a.y * k);
        public double Length => Math.Sqrt(x * x + y * y);
        public override string ToString() => $"({x:0.###}, {y:0.###})";
    }

    /// <summary>Quaternion with three.js conventions (Euler order XYZ by default).</summary>
    public struct Q4
    {
        public double x, y, z, w;
        public Q4(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static readonly Q4 Identity = new Q4(0, 0, 0, 1);

        /// <summary>Same as THREE.Quaternion.setFromEuler with order 'XYZ' (radians).</summary>
        public static Q4 Euler(double rx, double ry, double rz)
        {
            double c1 = Math.Cos(rx / 2), c2 = Math.Cos(ry / 2), c3 = Math.Cos(rz / 2);
            double s1 = Math.Sin(rx / 2), s2 = Math.Sin(ry / 2), s3 = Math.Sin(rz / 2);
            return new Q4(
                s1 * c2 * c3 + c1 * s2 * s3,
                c1 * s2 * c3 - s1 * c2 * s3,
                c1 * c2 * s3 + s1 * s2 * c3,
                c1 * c2 * c3 - s1 * s2 * s3);
        }

        /// <summary>Euler with order 'YXZ' (used by the walk camera).</summary>
        public static Q4 EulerYXZ(double rx, double ry, double rz) => AxisAngle(V3.Up, ry) * AxisAngle(new V3(1, 0, 0), rx) * AxisAngle(new V3(0, 0, 1), rz);

        public static Q4 AxisAngle(V3 axis, double angle)
        {
            var a = axis.Normalized; double s = Math.Sin(angle / 2);
            return new Q4(a.x * s, a.y * s, a.z * s, Math.Cos(angle / 2));
        }

        public static Q4 Yaw(double ry) => AxisAngle(V3.Up, ry);

        /// <summary>THREE.Quaternion.setFromUnitVectors.</summary>
        public static Q4 FromUnitVectors(V3 from, V3 to)
        {
            double r = V3.Dot(from, to) + 1;
            Q4 q;
            if (r < 1e-9)
            {
                r = 0;
                q = Math.Abs(from.x) > Math.Abs(from.z) ? new Q4(-from.y, from.x, 0, r) : new Q4(0, -from.z, from.y, r);
            }
            else
            {
                var c = V3.Cross(from, to);
                q = new Q4(c.x, c.y, c.z, r);
            }
            return q.Normalized;
        }

        public Q4 Normalized
        {
            get
            {
                double l = Math.Sqrt(x * x + y * y + z * z + w * w);
                return l < 1e-12 ? Identity : new Q4(x / l, y / l, z / l, w / l);
            }
        }

        public static Q4 operator *(Q4 a, Q4 b) => new Q4(
            a.x * b.w + a.w * b.x + a.y * b.z - a.z * b.y,
            a.y * b.w + a.w * b.y + a.z * b.x - a.x * b.z,
            a.z * b.w + a.w * b.z + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

        public V3 Rotate(V3 v)
        {
            double ix = w * v.x + y * v.z - z * v.y, iy = w * v.y + z * v.x - x * v.z, iz = w * v.z + x * v.y - y * v.x, iw = -x * v.x - y * v.y - z * v.z;
            return new V3(ix * w + iw * -x + iy * -z - iz * -y, iy * w + iw * -y + iz * -x - ix * -z, iz * w + iw * -z + ix * -y - iy * -x);
        }
    }

    /// <summary>Affine transform (rotation/scale 3x3 + translation), row-major.</summary>
    public struct M4
    {
        public double m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23;

        public static readonly M4 Identity = new M4 { m00 = 1, m11 = 1, m22 = 1 };

        public static M4 TRS(V3 t, Q4 q, V3 s)
        {
            double x = q.x, y = q.y, z = q.z, w = q.w;
            double x2 = x + x, y2 = y + y, z2 = z + z, xx = x * x2, xy = x * y2, xz = x * z2, yy = y * y2, yz = y * z2, zz = z * z2, wx = w * x2, wy = w * y2, wz = w * z2;
            return new M4
            {
                m00 = (1 - (yy + zz)) * s.x, m01 = (xy - wz) * s.y, m02 = (xz + wy) * s.z, m03 = t.x,
                m10 = (xy + wz) * s.x, m11 = (1 - (xx + zz)) * s.y, m12 = (yz - wx) * s.z, m13 = t.y,
                m20 = (xz - wy) * s.x, m21 = (yz + wx) * s.y, m22 = (1 - (xx + yy)) * s.z, m23 = t.z
            };
        }

        public static M4 operator *(M4 a, M4 b) => new M4
        {
            m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20,
            m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21,
            m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22,
            m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03,
            m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20,
            m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21,
            m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22,
            m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13,
            m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20,
            m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21,
            m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22,
            m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23
        };

        public V3 Point(V3 p) => new V3(m00 * p.x + m01 * p.y + m02 * p.z + m03, m10 * p.x + m11 * p.y + m12 * p.z + m13, m20 * p.x + m21 * p.y + m22 * p.z + m23);
        public V3 Vector(V3 v) => new V3(m00 * v.x + m01 * v.y + m02 * v.z, m10 * v.x + m11 * v.y + m12 * v.z, m20 * v.x + m21 * v.y + m22 * v.z);

        /// <summary>Transforms a normal with the inverse-transpose of the 3x3 part.</summary>
        public V3 Normal(V3 n)
        {
            double a = m00, b = m01, c = m02, d = m10, e = m11, f = m12, g = m20, h = m21, k = m22;
            double A = e * k - f * h, B = -(d * k - f * g), C = d * h - e * g;
            double D = -(b * k - c * h), E = a * k - c * g, F = -(a * h - b * g);
            double G = b * f - c * e, H = -(a * f - c * d), K = a * e - b * d;
            // inverse-transpose up to a positive/negative scale; normalise afterwards and fix sign by determinant
            double det = a * A + b * B + c * C;
            var r = new V3(A * n.x + B * n.y + C * n.z, D * n.x + E * n.y + F * n.z, G * n.x + H * n.y + K * n.z);
            if (det < 0) r = -r;
            return r.Normalized;
        }

        public V3 Translation => new V3(m03, m13, m23);
        public bool Mirrors => (m00 * (m11 * m22 - m12 * m21) - m01 * (m10 * m22 - m12 * m20) + m02 * (m10 * m21 - m11 * m20)) < 0;
    }

    public static class MathX
    {
        public const double PI = Math.PI;
        public const double TAU = Math.PI * 2;
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        public static double SmoothStep(double e0, double e1, double x) { double t = Clamp((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t); }
    }
}
