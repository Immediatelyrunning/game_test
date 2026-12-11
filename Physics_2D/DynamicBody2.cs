#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 动力学体：角色 / 箱子 / 掉落物。受重力、力、冲量与碰撞分离。
    /// 非 sealed：可以派生 CharacterBody2 之类的适配体，覆写 OnPostStep 回写旧数据模型。
    /// </summary>
    public class DynamicBody2 : Body2
    {
        public DynamicBody2(Vector2 pos, float angle = 0f) : base(pos, angle, BodyType2.Dynamic) { }
    }
}
