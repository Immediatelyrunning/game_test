#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 凸多边形 vs 凸多边形：SAT 找参考面 + Sutherland–Hodgman 裁剪，产出 1~2 个接触点。
    /// </summary>
    public sealed class PolygonPolygonAlgorithm : ICollisionAlgorithm
    {
        static float FindMaxSeparation(PolygonShape a, in Transform2 ta,
                                       PolygonShape b, in Transform2 tb, out int face)
        {
            a.UpdateWorld(ta); b.UpdateWorld(tb);
            float best = -float.MaxValue; face = 0;
            for (int i = 0; i < a.Count; i++)
            {
                Vector2 n = a.WorldNormals[i], v = a.WorldVerts[i];
                float minDot = float.MaxValue;
                for (int j = 0; j < b.Count; j++)
                {
                    float d = Vector2.Dot(n, b.WorldVerts[j] - v);
                    if (d < minDot) minDot = d;
                }
                if (minDot > best) { best = minDot; face = i; }
            }
            return best;
        }

        static int FindIncidentEdge(Vector2 refN, PolygonShape inc)
        {
            int best = 0; float min = float.MaxValue;
            for (int i = 0; i < inc.Count; i++)
            {
                float d = Vector2.Dot(refN, inc.WorldNormals[i]);
                if (d < min) { min = d; best = i; }
            }
            return best;
        }

        static int ClipSegment(Vector2[] inp, Vector2 n, float offset, Vector2[] outp)
        {
            int cnt = 0;
            float d0 = Vector2.Dot(n, inp[0]) - offset;
            float d1 = Vector2.Dot(n, inp[1]) - offset;
            if (d0 <= 0f) outp[cnt++] = inp[0];
            if (d1 <= 0f) outp[cnt++] = inp[1];
            if (d0 * d1 < 0f)
            {
                float t = d0 / (d0 - d1);
                if (cnt < 2) outp[cnt++] = inp[0] + (inp[1] - inp[0]) * t;
            }
            return cnt;
        }

        public bool Collide(Shape2 sa, in Transform2 ta, Shape2 sb, in Transform2 tb, out Manifold2 m)
        {
            m = new Manifold2 { Count = 0 };   // 恒定非空：Count==0 就是「没碰上」
            var A = (PolygonShape)sa; var B = (PolygonShape)sb;
            float sepA = FindMaxSeparation(A, ta, B, tb, out int fA);
            if (sepA > 0f) return false;
            float sepB = FindMaxSeparation(B, tb, A, ta, out int fB);
            if (sepB > 0f) return false;

            bool flip = sepB > sepA + 0.001f;   // 轻微偏向 A，避免来回抖动
            PolygonShape refP = flip ? B : A, incP = flip ? A : B;
            int refFace = flip ? fB : fA;
            refP.UpdateWorld(flip ? tb : ta);
            incP.UpdateWorld(flip ? ta : tb);

            Vector2 refN = refP.WorldNormals[refFace];
            Vector2 v1 = refP.WorldVerts[refFace];
            Vector2 v2 = refP.WorldVerts[(refFace + 1) % refP.Count];
            Vector2 side = V2.SafeNormalize(v2 - v1);

            int incFace = FindIncidentEdge(refN, incP);
            Vector2[] seg = { incP.WorldVerts[incFace], incP.WorldVerts[(incFace + 1) % incP.Count] };
            Vector2[] tmp = new Vector2[2];
            int n1 = ClipSegment(seg, -side, -Vector2.Dot(side, v1), tmp);
            if (n1 < 2) return false;
            Vector2[] seg2 = { tmp[0], tmp[1] };
            Vector2[] clipped = new Vector2[2];
            int n2 = ClipSegment(seg2, side, Vector2.Dot(side, v2), clipped);
            if (n2 < 1) return false;

            m = new Manifold2 { Normal = flip ? -refN : refN, Count = 0 };
            for (int i = 0; i < n2 && m.Count < 2; i++)
            {
                float s = Vector2.Dot(refN, clipped[i] - v1);
                if (s > 0f) continue;                  // 还在参考面外侧
                var p = m.Points[m.Count];
                p.Id = (refFace << 16) | (incFace << 8) | i;
                p.Separation = s;
                p.Point = clipped[i];
                m.Count++;
            }
            return m.Count > 0;
        }
    }
}
