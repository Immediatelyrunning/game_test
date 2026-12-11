#nullable enable
using System;
using System.Drawing;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 用 RectangleF 描述形状的矩形体。
    ///
    /// 【为什么还要一个 _proxy】
    /// RectangleF 只能表达轴对齐矩形；刚体一旦有 Angle，真实形状是旋转后的 OBB。
    /// 所以物理判定仍交给「四条边 + 外法线」的凸多边形（SAT / 裁剪），
    /// 本类内部缓存一个复用的 PolygonShape 代理，窄相零新算法、零每帧分配。
    /// RectangleF 在这里承担的是「直观描述 + 渲染/编辑器接口」，不是求解数据结构。
    ///
    /// 【坐标约定】
    /// LocalRect 是【局部】矩形，相对刚体质心；用 Centered(w,h) 得到居中矩形。
    /// 想要「传一个世界矩形直接建体」请用 PhysicsWorld2D.AddRect / AddStaticRect。
    /// WorldRect / WorldCorners 是 UpdateWorld 后由 Transform2 算出的世界表示，随刚体每帧更新。
    /// </summary>
    public sealed class RectangleFShape : Shape2
    {
        /// <summary>局部矩形（相对刚体质心）。</summary>
        public RectangleF LocalRect;

        /// <summary>世界轴对齐外接矩形，可直接 g.FillRectangle(brush, WorldRect)。旋转后这是 AABB，不是真实四边形。</summary>
        public RectangleF WorldRect { get; private set; }

        /// <summary>旋转后的精确四角，顺时针序；要画得和撞得一致就用它 DrawPolygon。</summary>
        public readonly PointF[] WorldCorners = new PointF[4];

        /// <summary>复用的凸多边形代理，局部几何与 LocalRect 严格同步。</summary>
        readonly PolygonShape _proxy;

        public RectangleFShape(RectangleF localRect, Material2 mat)
            : base(mat)
        {
            if (localRect.Width <= 0f || localRect.Height <= 0f)
                throw new ArgumentException("矩形宽高必须为正");
            LocalRect = localRect;

            float w = localRect.Width, h = localRect.Height;
            float area = w * h;
            Mass = mat.Density * area;
            Inertia = Mass * (w * w + h * h) / 12f;
            Centroid = new Vector2(localRect.X + w / 2f, localRect.Y + h / 2f);

            // Box 生成的是「以质心为原点」的四顶点；再平移到 LocalRect 的偏移位置。
            _proxy = PolygonShape.Box(w, h, mat);
            _proxy.Shift(Centroid);
        }

        /// <summary>生成以质心为原点的居中局部矩形——最常用的构造方式。</summary>
        public static RectangleF Centered(float w, float h) =>
            new RectangleF(-w / 2f, -h / 2f, w, h);

        /// <summary>由世界矩形拆出「中心」与「居中局部矩形」，供工厂方法使用。</summary>
        public static RectangleF FromWorld(RectangleF worldRect, out Vector2 center)
        {
            center = new Vector2(worldRect.X + worldRect.Width / 2f,
                                 worldRect.Y + worldRect.Height / 2f);
            return Centered(worldRect.Width, worldRect.Height);
        }

        public override ShapeKind Kind => ShapeKind.Rectangle;
        public override RectangleF? AsRectangle() => LocalRect;
        public override PolygonShape? AsConvexPolygon() => _proxy;

        public override void Shift(Vector2 d)
        {
            LocalRect = new RectangleF(LocalRect.X + d.X, LocalRect.Y + d.Y,
                                       LocalRect.Width, LocalRect.Height);
            Centroid += d;
            _proxy.Shift(d);        // 代理必须一起挪，否则碰撞位置和描述会脱节
        }

        public override void UpdateWorld(in Transform2 t)
        {
            _proxy.UpdateWorld(t);

            float l = LocalRect.X, r = LocalRect.Right, tp = LocalRect.Y, b = LocalRect.Bottom;
            Vector2[] corners =
            {
                t.ToWorld(new Vector2(l, tp)), t.ToWorld(new Vector2(r, tp)),
                t.ToWorld(new Vector2(r, b)),  t.ToWorld(new Vector2(l, b))
            };
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var p = corners[i];
                WorldCorners[i] = new PointF(p.X, p.Y);
                minX = MathF.Min(minX, p.X); minY = MathF.Min(minY, p.Y);
                maxX = MathF.Max(maxX, p.X); maxY = MathF.Max(maxY, p.Y);
            }
            WorldRect = new RectangleF(minX, minY, maxX - minX, maxY - minY);
        }

        public override Aabb2 ComputeAabb(in Transform2 t) => _proxy.ComputeAabb(t);

        public override bool RayCast(Vector2 o, Vector2 d, float maxT, in Transform2 t,
                                     out float hitT, out Vector2 normal) =>
            _proxy.RayCast(o, d, maxT, t, out hitT, out normal);
    }
}
