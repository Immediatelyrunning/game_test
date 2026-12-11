#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>射线查询结果。Fraction 是命中距离 / maxDist。</summary>
    public readonly struct RayHit2
    {
        public readonly Body2? Body;
        public readonly Shape2? Shape;
        public readonly Vector2 Point, Normal;
        public readonly float Fraction;
        public RayHit2(Body2? b, Shape2? s, Vector2 p, Vector2 n, float f)
        { Body = b; Shape = s; Point = p; Normal = n; Fraction = f; }
        public bool Hit => Body != null;
    }
}
