#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>
    /// 形状种类，用于碰撞算法注册表的双分派键。
    /// Rectangle 是「用 RectangleF 描述的矩形」，窄相会先把它归一化成凸多边形代理，
    /// 因此算法表不需要为它新增条目，仍复用三张原表。
    /// </summary>
    public enum ShapeKind { Circle = 0, Polygon = 1, Rectangle = 2 }
}
