#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 2D 向量数学工具。坐标系沿用项目：X 向右、Y 向下为正，角度增大 = 视觉顺时针。
    /// 顶点顺序 (0,0)->(w,0)->(w,h)->(0,h) 的外法线是 (e.Y, -e.X)。
    /// </summary>
    public static class V2
    {
        public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
        /// <summary>ω × r：角速度与位矢的叉积，得到该点的线速度。</summary>
        public static Vector2 Cross(float s, Vector2 v) => new Vector2(-s * v.Y, s * v.X);
        public static Vector2 Cross(Vector2 v, float s) => new Vector2(s * v.Y, -s * v.X);
        /// <summary>顺时针顶点序的边外法线方向（未归一化）。</summary>
        public static Vector2 Right(Vector2 v) => new Vector2(v.Y, -v.X);
        public static Vector2 Rotate(Vector2 v, float a)
        {
            float c = MathF.Cos(a), s = MathF.Sin(a);
            return new Vector2(c * v.X - s * v.Y, s * v.X + c * v.Y);
        }
        public static Vector2 SafeNormalize(Vector2 v)
        {
            float l2 = v.LengthSquared();
            return l2 > 1e-12f ? v / MathF.Sqrt(l2) : new Vector2(0f, -1f);
        }
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
