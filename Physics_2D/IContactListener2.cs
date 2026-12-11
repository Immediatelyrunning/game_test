#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>接触事件回调，对齐 Box2D / Unity 的 Begin / End / Pre / Post。</summary>
    public interface IContactListener2
    {
        void BeginContact(Contact2 c);
        void EndContact(Contact2 c);
        void PreSolve(Contact2 c);
        void PostSolve(Contact2 c);
    }
}
