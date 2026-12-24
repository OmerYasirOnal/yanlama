// Unity'nin, araç fiziğinin kullandığı kadarının küçük taklidi: düz zemin, istenirse basamak ve kasis. Oyuna girmez.
using System;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)]
    public class DefaultExecutionOrder : Attribute
    {
        public DefaultExecutionOrder(int i) { }
    }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f, Deg2Rad = .01745329f, PI = 3.1415927f;
        public static float Abs(float a) => MathF.Abs(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Tan(float a) => MathF.Tan(a);
        public static float Atan(float a) => MathF.Atan(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Sign(float a) => a >= 0 ? 1 : -1;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float c, float t, float d) => Abs(t - c) <= d ? t : c + Sign(t - c) * d;

        public static float SmoothStep(float a, float b, float t)
        {
            t = Clamp01(t);
            return a + (b - a) * t * t * (3 - 2 * t);
        }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new(0, 0, 0);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 right => new(1, 0, 0);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => new(a.x / s, a.y / s, a.z / s);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - n * (Dot(v, n) / n.sqrMagnitude);

        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 eksen)
        {
            float c = Math.Clamp(Dot(a, b) / MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude), -1, 1);
            return MathF.Acos(c) * Mathf.Rad2Deg * Mathf.Sign(Dot(eksen, Cross(a, b)));
        }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new(0, 0, 0, 1);

        public static Quaternion operator *(Quaternion a, Quaternion b) => new(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }

        static Quaternion Eksen(Vector3 a, float derece)
        {
            float h = derece * Mathf.Deg2Rad / 2, s = MathF.Sin(h);
            return new(a.x * s, a.y * s, a.z * s, MathF.Cos(h));
        }

        public static Quaternion Euler(float x, float y, float z) => Eksen(Vector3.up, y) * Eksen(Vector3.right, x) * Eksen(Vector3.forward, z);
        public Quaternion Ters => new(-x, -y, -z, w);

        public Quaternion Birim()
        {
            float m = MathF.Sqrt(x * x + y * y + z * z + w * w);
            return new(x / m, y / m, z / m, w / m);
        }
    }

    public class Transform
    {
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 TransformPoint(Vector3 p) => position + rotation * p;
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
    }

    public enum RigidbodyInterpolation { None, Interpolate }
    public enum CollisionDetectionMode { Discrete, ContinuousDynamic }
    public enum QueryTriggerInteraction { Ignore }

    public class Collider
    {
        public string name = "zemin_yol";
        public static implicit operator bool(Collider c) => c != null;
    }

    public struct RaycastHit
    {
        public float distance;
        public Vector3 normal, point;
        public Collider collider;
    }

    public static class Physics
    {
        static readonly Collider zemin = new();
        /// Zeminin adı: "zemin_yol", "zemin_arsa", "zemin_park"...
        public static string Zemin { get => zemin.name; set => zemin.name = value; }
        /// Zemin yüksekliği (x, z). Boşsa düz.
        public static Func<float, float, float> Yukseklik;

        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float max, int mask, QueryTriggerInteraction q)
        {
            h = default;
            if (d.y > -1e-4f)
                return false;

            float t = -o.y / d.y, y = 0;
            for (int i = 0; i < 3 && Yukseklik != null; i++)
            {
                y = Yukseklik(o.x + d.x * t, o.z + d.z * t);
                t = (y - o.y) / d.y;
            }

            if (t < 0 || t > max)
                return false;

            var n = Vector3.up;
            var p = o + d * t;
            if (Yukseklik != null)
            {
                float ex = (Yukseklik(p.x + .01f, p.z) - y) / .01f, ez = (Yukseklik(p.x, p.z + .01f) - y) / .01f;
                if (MathF.Abs(ex) + MathF.Abs(ez) < 2)
                    n = new Vector3(-ex, 1, -ez).normalized;
            }

            h = new RaycastHit{distance = t, normal = n, point = p, collider = zemin};
            return true;
        }
    }

    public static class Time
    {
        public static float fixedDeltaTime = .005f;
    }

    public struct Color
    {
        public Color(float r, float g, float b) { }
    }

    public class Rigidbody
    {
        public Transform t;
        public bool isKinematic;
        public float mass = 1, linearDamping, angularDamping, maxAngularVelocity, sleepThreshold;
        public Vector3 centerOfMass, inertiaTensor = new(1, 1, 1), linearVelocity, angularVelocity;
        public Quaternion inertiaTensorRotation;
        public RigidbodyInterpolation interpolation;
        public CollisionDetectionMode collisionDetectionMode;
        Vector3 kuvvet, moment;
        Vector3 Merkez => t.TransformPoint(centerOfMass);
        public Vector3 position { get => t.position; set => t.position = value; }
        public Quaternion rotation { get => t.rotation; set => t.rotation = value; }
        public void AddForce(Vector3 f) => kuvvet += f;
        public void AddTorque(Vector3 m) => moment += m;
        public void AddRelativeTorque(float x, float y, float z) => moment += t.rotation * new Vector3(x, y, z);
        public Vector3 GetPointVelocity(Vector3 p) => linearVelocity + Vector3.Cross(angularVelocity, p - Merkez);

        public void AddForceAtPosition(Vector3 f, Vector3 p)
        {
            kuvvet += f;
            moment += Vector3.Cross(p - Merkez, f);
        }

        public void Ilerlet(float dt)
        {
            linearVelocity += (kuvvet / mass + new Vector3(0, -9.81f, 0)) * dt;
            var m = t.rotation.Ters * moment;
            m = new(m.x / inertiaTensor.x, m.y / inertiaTensor.y, m.z / inertiaTensor.z);
            angularVelocity = (angularVelocity + t.rotation * m * dt) * (1 - angularDamping * dt);
            kuvvet = moment = Vector3.zero;

            var c = Merkez + linearVelocity * dt;
            float hiz = angularVelocity.magnitude;
            if (hiz > 1e-6f)
            {
                var n = angularVelocity / hiz;
                float s = MathF.Sin(hiz * dt / 2);
                t.rotation = (new Quaternion(n.x * s, n.y * s, n.z * s, MathF.Cos(hiz * dt / 2)) * t.rotation).Birim();
            }

            t.position = c - t.rotation * centerOfMass;
        }
    }

    public class MonoBehaviour
    {
        public Transform transform = new();
        Rigidbody govde;

        public T GetComponent<T>() where T : class
        {
            govde ??= new Rigidbody{t = transform};
            return govde as T;
        }
    }
}

namespace Yanlama
{
    public class Hit { }
}
