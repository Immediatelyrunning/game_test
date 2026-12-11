#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 圆 vs 凸多边形（最近点法，1 个接触点）。
    /// 约定调用时第一个参数是 Circle、第二个是 Polygon；法线返回「圆 → 多边形」。
    /// </summary>
    public sealed class CirclePolygonAlgorithm : ICollisionAlgorithm
    {
        public bool Collide(Shape2 sa, in Transform2 ta, Shape2 sb, in Transform2 tb, out Manifold2 m)
        {
            m = new Manifold2 { Count = 0 };   // 恒定非空：Count==0 就是「没碰上」
            var c = (CircleShape)sa; var poly = (PolygonShape)sb;
            c.UpdateWorld(ta); poly.UpdateWorld(tb);
            Vector2 cc = c.WorldCenter;

            float bestSep = -float.MaxValue; int bestFace = 0;
            bool inside = true;
            for (int i = 0; i < poly.Count; i++)
            {
                float s = Vector2.Dot(poly.WorldNormals[i], cc - poly.WorldVerts[i]);
                if (s > 0f) inside = false;
                if (s > bestSep) { bestSep = s; bestFace = i; }
            }

            Vector2 u;        // 由多边形指向圆心
            float separation;
            Vector2 point;
            int feature;      // 稳定特征 id，供 warm starting 跨帧匹配

            if (inside)
            {
                u = poly.WorldNormals[bestFace];
                separation = bestSep - c.Radius;
                point = cc - u * bestSep;                 // 投影到最浅面上
                feature = bestFace;
            }
            else
            {
                float minD2 = float.MaxValue; Vector2 q = default; int edge = 0;
                for (int i = 0; i < poly.Count; i++)
                {
                    Vector2 v1 = poly.WorldVerts[i], v2 = poly.WorldVerts[(i + 1) % poly.Count];
                    Vector2 e = v2 - v1;
                    float t = V2.Clamp(Vector2.Dot(cc - v1, e) / MathF.Max(1e-9f, e.LengthSquared()), 0f, 1f);
                    Vector2 near = v1 + e * t;
                    float d2 = (cc - near).LengthSquared();
                    if (d2 < minD2) { minD2 = d2; q = near; edge = i; }
                }
                float dist = MathF.Sqrt(minD2);
                if (dist >= c.Radius) return false;
                u = dist > 1e-8f ? (cc - q) / dist : -poly.WorldNormals[edge];
                separation = dist - c.Radius;             // 负值 = 穿透
                point = q;
                feature = 100 + edge;
            }

            // 与其它算法一致：返回「第一个参数 → 第二个参数」的法线。
            // 这里第一个是 Circle，第二个是 Polygon，故 A→B = circle→poly = -u。
            m = new Manifold2 { Normal = -u, Count = 1 };
            var p = m.Points[0];
            p.Id = feature; p.Separation = separation;
            p.Point = point;
            return true;
        }
    }
}
