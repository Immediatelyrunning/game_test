#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>凸多边形。顶点按 (左上→右上→右下→左下) 的顺时针序，内部会自动归一化到质心。</summary>
    public sealed class PolygonShape : Shape2
    {
        public Vector2[] LocalVerts;
        public Vector2[] WorldVerts;
        public Vector2[] WorldNormals;
        public int Count => LocalVerts.Length;

        PolygonShape(Vector2[] verts, Material2 mat) : base(mat)
        {
            LocalVerts = verts;
            WorldVerts = new Vector2[verts.Length];
            WorldNormals = new Vector2[verts.Length];
            NormalizeToCentroid();
        }

        /// <summary>盒：局部坐标以质心为原点。</summary>
        public static PolygonShape Box(float w, float h, Material2 mat) =>
            new PolygonShape(new[]
            {
                new Vector2(-w/2f, -h/2f), new Vector2(w/2f, -h/2f),
                new Vector2(w/2f,  h/2f), new Vector2(-w/2f, h/2f)
            }, mat);

        public static PolygonShape FromVerts(Vector2[] verts, Material2 mat) =>
            new PolygonShape((Vector2[])verts.Clone(), mat);

        /// <summary>积分求面积/质心/惯量，并把顶点整体平移使局部原点 = 质心。</summary>
        void NormalizeToCentroid()
        {
            // 约定顺时针顶点序（屏幕系 Y 向下）；若传入 CCW 自动反转，保证外法线正确。
            float signedArea = 0f;
            for (int i = 0; i < Count; i++)
                signedArea += 0.5f * V2.Cross(LocalVerts[i], LocalVerts[(i + 1) % Count]);
            if (MathF.Abs(signedArea) < 1e-8f) throw new ArgumentException("多边形面积为零");
            if (signedArea < 0f) { Array.Reverse(LocalVerts); signedArea = -signedArea; }

            // 三角扇积分（density = 1 的原始量）：
            //   area   += Cross(p1,p2)/2
            //   center += (p1+p2)*Cross(p1,p2)/6
            //   I_origin += Cross(p1,p2)*( |p1|² + p1·p2 + |p2|² )/12
            float area = 0f, iOrigin = 0f;
            Vector2 c = Vector2.Zero;
            for (int i = 0; i < Count; i++)
            {
                Vector2 p1 = LocalVerts[i], p2 = LocalVerts[(i + 1) % Count];
                float cross = V2.Cross(p1, p2);
                area += 0.5f * cross;
                c += (p1 + p2) * (cross / 6f);
                iOrigin += cross * (Vector2.Dot(p1, p1) + Vector2.Dot(p1, p2) + Vector2.Dot(p2, p2)) / 12f;
            }
            if (MathF.Abs(area) < 1e-8f) throw new ArgumentException("多边形面积为零");
            c /= area;
            for (int i = 0; i < Count; i++) LocalVerts[i] -= c;      // 局部原点 = 质心
            float iCentroid = iOrigin - area * Vector2.Dot(c, c);      // 平行轴定理
            Mass = Material.Density * area;
            Inertia = MathF.Max(0f, Material.Density * iCentroid);
            Centroid = Vector2.Zero;
        }

        public override ShapeKind Kind => ShapeKind.Polygon;
        /// <summary>自己就是凸多边形，直接返回 this，归一化零开销。</summary>
        public override PolygonShape? AsConvexPolygon() => this;
        public override void Shift(Vector2 d)
        {
            for (int i = 0; i < Count; i++) LocalVerts[i] += d;
            Centroid += d;  // 累加：AddShape 多次时质心会连续平移
        }
        public override void UpdateWorld(in Transform2 t)
        {
            for (int i = 0; i < Count; i++) WorldVerts[i] = t.ToWorld(LocalVerts[i]);
            for (int i = 0; i < Count; i++)
            {
                Vector2 e = WorldVerts[(i + 1) % Count] - WorldVerts[i];
                WorldNormals[i] = V2.SafeNormalize(V2.Right(e));
            }
        }
        public override Aabb2 ComputeAabb(in Transform2 t)
        {
            Vector2 mn = new Vector2(float.MaxValue), mx = new Vector2(float.MinValue);
            for (int i = 0; i < Count; i++)
            {
                Vector2 p = t.ToWorld(LocalVerts[i]);
                mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p);
            }
            return new Aabb2(mn, mx);
        }
        public override bool RayCast(Vector2 o, Vector2 d, float maxT, in Transform2 t,
                                     out float hitT, out Vector2 normal)
        {
            hitT = 0f; normal = default;
            UpdateWorld(t);
            float enter = 0f, exit = maxT;
            Vector2 enterN = default;
            bool found = false;
            // 起点若落在多边形内部（例如允许穿透 slop 时脚底已在平台里），
            // 没有任何「从外进入」的面，found 会一直是 false —— 必须单独兜住，否则漏检。
            bool insideAll = true;
            float maxNum = -float.MaxValue;
            Vector2 insideN = default;
            for (int i = 0; i < Count; i++)
            {
                Vector2 n = WorldNormals[i], v = WorldVerts[i];
                float denom = Vector2.Dot(n, d);
                float num = Vector2.Dot(n, o - v);
                if (num > 0f) insideAll = false;
                if (num > maxNum) { maxNum = num; insideN = n; }
                if (MathF.Abs(denom) < 1e-9f)
                {
                    if (num > 0f) return false;       // 平行且在面外
                    continue;
                }
                float tt = -num / denom;
                if (denom < 0f)                       // 从外进入
                {
                    if (tt > enter) { enter = tt; enterN = n; found = true; }
                }
                else if (tt < exit) exit = tt;
                if (enter > exit) return false;
            }
            if (insideAll && maxNum <= 0f)
            {
                hitT = 0f; normal = insideN;        // 起点在内部：立即命中，取最浅面的外法线
                return true;
            }
            if (!found || enter < 0f || enter > maxT) return false;
            hitT = enter; normal = enterN;
            return true;
        }
    }
}
