#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>单个接触点。Id 用于跨帧匹配 warm-start 冲量，Pn/Pt 是累积冲量。</summary>
    public sealed class ContactPoint2
    {
        public Vector2 Point;
        public float Separation;        // < 0 表示穿透
        public int Id;                  // 特征 id：跨帧匹配 warm-start 冲量
        public float Pn, Pt;            // 累积法向/切向冲量
        public float MassNormal, MassTangent, Bias, Bounce;
        public Vector2 RA, RB;
    }
}
