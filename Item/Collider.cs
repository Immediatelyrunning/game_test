using System.Numerics;
namespace game_test.Item
{
    ///<summary>
    /// 碰撞箱类（纯数据）。
    /// 【Physics2D 接入】去掉 : Base_class —— 原来每生成一个方块就往 Object_manager
    /// 塞一个碰撞箱，被 runner 空转 Update 60 次/秒；36 区块 × 10 方块 = 360 个空对象。
    /// 物理判定现在由 PhysicsWorld2D 的 Shape2 负责，这里只保留给旧代码读矩形。
    /// </summary>
    public class Collider
    {
        public enum HitSide { None, Left, Right, Top, Bottom }
        public struct HitInfo
        {
            public bool IsHit;
            public HitSide Side;
            public float PushX;
            public float PushY;
        }
        float width_lenth;
        float height_lenth;
        public float friction = 0.7f;
        public Vector2 Point_upleft => (Vector2)Collider_rectangle.Location;
        public Vector2 Point_downright => (Vector2)Collider_rectangle.Location + new Vector2(width_lenth, height_lenth);
        public float Left => Collider_rectangle.Left;
        public float Right => Collider_rectangle.Right;
        public float Top => Collider_rectangle.Top;
        public float Bottom => Collider_rectangle.Bottom;
        public float Width => Collider_rectangle.Width;
        public float Height => Collider_rectangle.Height;
        public Vector2 center_point => (Point_upleft + Point_downright) / 2;
        /// <summary>碰撞箱矩形</summary>
        public RectangleF Collider_rectangle;
        public Collider(Vector2 point, float width, float height)
        {
            width_lenth = width;
            height_lenth = height;
            Collider_rectangle = new RectangleF(point.X, point.Y, width_lenth, height_lenth);
        }
        public Collider Collider_moved_rectangle(Vector2 point)
        {
            this.Collider_rectangle.Location = (PointF)point;
            return this;
        }
        Vector2 Point_moved(Vector2 point, float width, float height)
        {
            point.X += width;
            point.Y += height;
            return point;
        }
        public bool Is_colliding(Collider other) => Collider_rectangle.IntersectsWith(other.Collider_rectangle);
        /// <summary>最小穿透分离（旧接口保留，物理已不走它）</summary>
        public HitInfo Resolve(Collider other)
        {
            HitInfo info = default;
            if (other == null) return info;
            if (!Collider_rectangle.IntersectsWith(other.Collider_rectangle)) return info;
            RectangleF overlap = RectangleF.Intersect(Collider_rectangle, other.Collider_rectangle);
            info.IsHit = true;
            float selfCx = Collider_rectangle.X + (Collider_rectangle.Width / 2f);
            float otherCx = other.Collider_rectangle.X + (other.Collider_rectangle.Width / 2f);
            float selfCy = Collider_rectangle.Y + (Collider_rectangle.Height / 2f);
            float otherCy = other.Collider_rectangle.Y + (other.Collider_rectangle.Height / 2f);
            if (overlap.Width < overlap.Height)
            {
                if (selfCx < otherCx) { info.Side = HitSide.Right; info.PushX = -overlap.Width; }
                else { info.Side = HitSide.Left; info.PushX = overlap.Width; }
            }
            else
            {
                if (selfCy < otherCy) { info.Side = HitSide.Bottom; info.PushY = -overlap.Height; }
                else { info.Side = HitSide.Top; info.PushY = overlap.Height; }
            }
            return info;
        }
    }
}
