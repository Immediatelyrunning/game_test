#nullable enable
using System;
using System.Drawing;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 形状基类。形状用「局部几何 + Transform2」描述，而不是一个世界矩形：
    /// 刚体会旋转，RectangleF 是轴对齐的，装不下旋转后的 OBB。
    /// 因此这里给出两个把「描述」暴露出来的扩展钩子：
    ///   AsRectangle()     —— 能用 RectangleF 表达的形状返回局部矩形（渲染/编辑用）；
    ///   AsConvexPolygon() —— 返回复用的凸多边形代理（窄相用，零每帧分配）。
    /// 约定：局部顶点以「自身质心」为原点；Body2.RebuildMass() 会再整体平移到刚体质心。
    /// </summary>
    public abstract class Shape2
    {
        public abstract ShapeKind Kind { get; }
        public Material2 Material;
        public float Mass { get; protected set; }
        public float Inertia { get; protected set; }   // 关于自身质心
        public Vector2 Centroid { get; protected set; } // 局部坐标
        protected Shape2(Material2 mat) { Material = mat; }

        public abstract void Shift(Vector2 delta);
        public abstract Aabb2 ComputeAabb(in Transform2 t);
        public abstract void UpdateWorld(in Transform2 t);
        /// <summary>射线检测，返回 true 时 t∈[0,maxT] 且 normal 为命中面外法线。</summary>
        public abstract bool RayCast(Vector2 origin, Vector2 dir, float maxT, in Transform2 t,
                                     out float hitT, out Vector2 normal);

        /// <summary>
        /// 若该形状本身就是轴对齐矩形，返回它的【局部】RectangleF（相对刚体质心）；
        /// 圆、任意凸多边形返回 null。渲染层要世界矩形请用 Body2.Rect。
        /// </summary>
        public virtual RectangleF? AsRectangle() => null;

        /// <summary>
        /// 窄相归一化钩子：能当作凸多边形参与 SAT/裁剪的形状返回一个【复用】的代理，
        /// 这样 RectangleFShape 无需新增碰撞算法类即可复用现有三张算法表。
        /// 返回的代理局部几何必须与本形状同步（Shift 时一并移动）。
        /// </summary>
        public virtual PolygonShape? AsConvexPolygon() => null;
    }
}
