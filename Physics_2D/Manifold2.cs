#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>接触流形：最多 2 个接触点。Normal 恒为「A → B」。</summary>
    public sealed class Manifold2
    {
        public Vector2 Normal;
        public int Count;
        public readonly ContactPoint2[] Points = { new ContactPoint2(), new ContactPoint2() };
    }
}
