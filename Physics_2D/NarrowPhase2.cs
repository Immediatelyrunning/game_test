#nullable enable
namespace game_test.Physics_2D
{
    /// <summary>
    /// 窄相统一入口。
    /// ① 先把「可归一化成凸多边形」的形状（如 RectangleFShape）换成复用的代理；
    ///    于是 ShapeKind.Rectangle 无需新增算法类，直接复用三张原表，且零每帧分配。
    /// ② 再按 (小Kind, 大Kind) 查表，必要时交换并翻转法线，
    ///    保证返回的 Normal 恒为「调用方传入的 A → B」（转换不改变 A/B 顺序）。
    /// </summary>
    public static class NarrowPhase2
    {
        public static bool Collide(Shape2 a, in Transform2 ta, Shape2 b, in Transform2 tb,
                                   CollisionRegistry reg, out Manifold2 m)
        {
            m = new Manifold2 { Count = 0 };   // 恒定非空：Count==0 就是「没碰上」

            Shape2 ea = a.AsConvexPolygon() ?? a;
            Shape2 eb = b.AsConvexPolygon() ?? b;

            bool flip = ea.Kind > eb.Kind;
            ShapeKind k1 = flip ? eb.Kind : ea.Kind, k2 = flip ? ea.Kind : eb.Kind;
            if (!reg.TryGet(k1, k2, out var algo)) return false;
            bool ok = flip
                ? algo.Collide(eb, tb, ea, ta, out m)
                : algo.Collide(ea, ta, eb, tb, out m);
            if (ok && flip) m.Normal = -m.Normal;
            return ok;
        }
    }
}
