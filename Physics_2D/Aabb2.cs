#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>轴对齐包围盒，宽相与射线查询共用。</summary>
    public readonly struct Aabb2
    {
        public readonly Vector2 Min, Max;
        public Aabb2(Vector2 min, Vector2 max) { Min = min; Max = max; }
        public float MinX => Min.X;
        public float MaxX => Max.X;
        public bool Overlaps(in Aabb2 o) =>
            Min.X <= o.Max.X && Max.X >= o.Min.X && Min.Y <= o.Max.Y && Max.Y >= o.Min.Y;
        public Aabb2 Fatten(float m) => new Aabb2(Min - new Vector2(m), Max + new Vector2(m));
        public bool Contains(Vector2 p) =>
            p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y;
        public static Aabb2 Union(in Aabb2 a, in Aabb2 b) =>
            new Aabb2(Vector2.Min(a.Min, b.Min), Vector2.Max(a.Max, b.Max));
    }
}
