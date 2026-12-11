#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>圆 vs 圆：单接触点，法线由第一个圆指向第二个圆。</summary>
    public sealed class CircleCircleAlgorithm : ICollisionAlgorithm
    {
        public bool Collide(Shape2 sa, in Transform2 ta, Shape2 sb, in Transform2 tb, out Manifold2 m)
        {
            m = new Manifold2 { Count = 0 };   // 恒定非空：Count==0 就是「没碰上」
            var a = (CircleShape)sa; var b = (CircleShape)sb;
            a.UpdateWorld(ta); b.UpdateWorld(tb);
            Vector2 d = b.WorldCenter - a.WorldCenter;
            float r = a.Radius + b.Radius;
            float d2 = d.LengthSquared();
            if (d2 >= r * r) return false;
            float dist = MathF.Sqrt(d2);
            Vector2 n = dist > 1e-8f ? d / dist : new Vector2(0f, 1f);
            float pen = r - dist;
            m = new Manifold2 { Normal = n, Count = 1 };
            var p = m.Points[0];
            p.Id = 0; p.Separation = -pen;
            p.Point = a.WorldCenter + n * (a.Radius - pen * 0.5f);
            return true;
        }
    }
}
