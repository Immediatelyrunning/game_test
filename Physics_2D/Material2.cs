#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>
    /// 形状材质。接触时的摩擦取 √(μA·μB)、弹性取 max，所以材质必须挂在形状上而非刚体上。
    /// Density = 0 表示该形状不贡献质量（地面常用）。
    /// </summary>
    public struct Material2
    {
        public float Density;
        public float Friction;
        public float Restitution;
        public Material2(float density = 1f, float friction = 0.4f, float restitution = 0f)
        { Density = density; Friction = friction; Restitution = restitution; }
        public static Material2 Default => new Material2(1f, 0.4f, 0f);
        public static Material2 Bouncy => new Material2(1f, 0.25f, 0.75f);
        public static Material2 Ice => new Material2(1f, 0.02f, 0.05f);
        public static Material2 Ground => new Material2(0f, 0.7f, 0f);
    }
}
