#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>圆。LocalCenter 允许偏离刚体原点，用于构造复合刚体。</summary>
    public sealed class CircleShape : Shape2
    {
        public float Radius;
        public Vector2 LocalCenter;
        Vector2 _world;
        public Vector2 WorldCenter => _world;

        public CircleShape(float radius, Material2 mat, Vector2 localCenter = default)
            : base(mat)
        {
            Radius = radius; LocalCenter = localCenter; Centroid = localCenter;
            float area = MathF.PI * radius * radius;
            Mass = mat.Density * area;
            Inertia = 0.5f * Mass * radius * radius;
        }
        public override ShapeKind Kind => ShapeKind.Circle;
        public override void Shift(Vector2 d)
        {
            LocalCenter += d; Centroid = LocalCenter;
            // 惯量关于自身质心不变，Body2 会按平行轴定理加上 |Centroid|²
        }
        public override void UpdateWorld(in Transform2 t) => _world = t.ToWorld(LocalCenter);
        public override Aabb2 ComputeAabb(in Transform2 t) =>
            new Aabb2(t.ToWorld(LocalCenter) - new Vector2(Radius),
                      t.ToWorld(LocalCenter) + new Vector2(Radius));
        public override bool RayCast(Vector2 o, Vector2 d, float maxT, in Transform2 t,
                                     out float hitT, out Vector2 normal)
        {
            hitT = 0f; normal = default;
            Vector2 c = t.ToWorld(LocalCenter);
            Vector2 m = o - c;
            float a = Vector2.Dot(d, d);
            if (a < 1e-12f) return false;
            float b = 2f * Vector2.Dot(m, d);
            float cc = Vector2.Dot(m, m) - Radius * Radius;
            float disc = b * b - 4f * a * cc;
            if (disc < 0f) return false;
            float sq = MathF.Sqrt(disc);
            float t0 = (-b - sq) / (2f * a);
            float t1 = (-b + sq) / (2f * a);
            hitT = cc <= 0f ? MathF.Max(0f, t1) : t0;   // 起点在圆内 → 取出射点
            if (hitT < 0f || hitT > maxT) return false;
            normal = V2.SafeNormalize(o + d * hitT - c);
            return true;
        }
    }
}
