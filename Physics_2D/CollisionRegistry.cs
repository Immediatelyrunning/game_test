#nullable enable
using System.Collections.Generic;

namespace game_test.Physics_2D
{
    /// <summary>碰撞算法双分派表。表只存 (小Kind, 大Kind)，交换与法线翻转由 NarrowPhase2 处理。</summary>
    public sealed class CollisionRegistry
    {
        readonly Dictionary<(ShapeKind, ShapeKind), ICollisionAlgorithm> _map = new();
        public void Register(ShapeKind a, ShapeKind b, ICollisionAlgorithm algo) => _map[(a, b)] = algo;
        public bool TryGet(ShapeKind a, ShapeKind b, out ICollisionAlgorithm algo)
        {
            if (_map.TryGetValue((a, b), out var found)) { algo = found; return true; }
            algo = null!;
            return false;
        }
    }
}
