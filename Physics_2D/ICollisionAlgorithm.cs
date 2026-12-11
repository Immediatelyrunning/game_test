#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>
    /// 碰撞算法扩展点：新增形状时实现它，并在 PhysicsWorld2D.Algorithms
    /// 注册 (KindA, KindB) → 算法。约定返回的 Manifold2.Normal 为「第一个参数 → 第二个参数」。
    /// </summary>
    public interface ICollisionAlgorithm
    {
        bool Collide(Shape2 a, in Transform2 ta, Shape2 b, in Transform2 tb, out Manifold2 m);
    }
}
