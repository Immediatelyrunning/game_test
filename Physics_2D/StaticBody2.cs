#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>静止体：地面 / 墙 / 平台。invMass = 0，不受重力与冲量影响。</summary>
    public sealed class StaticBody2 : Body2
    {
        public StaticBody2(Vector2 pos, float angle = 0f) : base(pos, angle, BodyType2.Static) { Awake = false; }
        public override void OnPreStep(float dt) { }   // 静止体永不被力/冲量改变
    }
}
