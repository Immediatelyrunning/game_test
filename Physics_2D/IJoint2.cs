#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>约束接口：关节与接触走同一条求解管线（Prepare → SolveVelocity → SolvePosition）。</summary>
    public interface IJoint2
    {
        Body2 A { get; }
        Body2 B { get; }
        void Prepare(float dt);
        void SolveVelocity();
        bool SolvePosition();
    }
}
