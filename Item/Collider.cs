using System.Numerics;
using game_test.Base_class_floder;
namespace game_test.Item
{
    ///<summary>
    ///此单独类为碰撞箱类，我应该在这里加一个bool值来表示物体是否发生了碰撞
    ///这个碰撞箱只有矩形
    ///</summary>
    public class Collider : Base_class
    {
        public enum HitSide { None, Left, Right, Top, Bottom }
        public struct HitInfo
        {
            public bool IsHit;
            public HitSide Side;
            public float PushX;
            public float PushY;
        }
        float width_lenth;//获得宽度
        float height_lenth;//获得高度
        public float friction = 0.7f; // 摩擦系数，值越小摩擦力越大
        /// <summary>
        /// 左上角坐标
        /// </summary>
        public Vector2 Point_upleft
        {
            get
            {
                return (Vector2)Collider_rectangle.Location;
            }
        }
        /// <summary>
        /// 右下角坐标
        /// </summary>
        public Vector2 Point_downright
        {
            get
            {
                return (Vector2)Collider_rectangle.Location + new Vector2(width_lenth, height_lenth);
            }
        }
        public float Left => Collider_rectangle.Left;
        public float Right => Collider_rectangle.Right;
        public float Top => Collider_rectangle.Top;
        public float Bottom => Collider_rectangle.Bottom;
        public float Width => Collider_rectangle.Width;
        public float Height => Collider_rectangle.Height;
        public Vector2 center_point => (Point_upleft + Point_downright) / 2;
        /// <summary>
        /// 碰撞箱矩形
        /// </summary>
        public RectangleF Collider_rectangle;
        /// <summary>
        /// 创建碰撞箱
        /// </summary>
        /// <param name="point">碰撞箱坐标</param>
        public Collider(Vector2 point, float width, float height)
        {
            width_lenth = width;
            height_lenth = height;
            Collider_rectangle = new RectangleF(point.X, point.Y, width_lenth, height_lenth);
        }
        /// <summary>
        /// 移动碰撞箱矩形
        /// </summary>
        /// <param name="point">新的左上角坐标</param>
        public Collider Collider_moved_rectangle(Vector2 point)
        {
            this.Collider_rectangle.Location = (PointF)point;
            return this;
        }
        /// <summary>
        /// 右下角碰撞箱坐标
        /// 用于节省new开销
        /// </summary>
        /// <param name="point"></param>
        /// <param name="width"></param>
        /// <param name="height"></param>
        /// <returns></returns>
        Vector2 Point_moved(Vector2 point, float width, float height)
        {
            point.X += width;
            point.Y += height;
            return point;
        }
        /// <summary>
        /// 检测碰撞箱矩形是否重叠,无法判断是否左右碰撞
        /// </summary>
        /// <param name="other"></param>
        /// <returns></returns>
        public bool Is_colliding(Collider other)
        {
            return Collider_rectangle.IntersectsWith(other.Collider_rectangle);
        }
        /// <summary>
        /// 在 Is_colliding 为 true 的前提下，算出从哪个面撞的、需要把自身推出多少
        /// （Y 向下为正，和你项目一致）
        /// </summary>
        public HitInfo Resolve(Collider other)
        {
            HitInfo info = default;
            if (other == null)
            {
                return info;
            }
            if (!Collider_rectangle.IntersectsWith(other.Collider_rectangle))
                return info;
            RectangleF overlap = RectangleF.Intersect(Collider_rectangle, other.Collider_rectangle);
            // 浮点容错，贴边时交集极小直接无视
            //if (overlap.Width <= 0.0001f || overlap.Height <= 0.0001f)
            //return info;
            info.IsHit = true;
            float selfCx = Collider_rectangle.X + (Collider_rectangle.Width / 2f);
            float otherCx = other.Collider_rectangle.X + (other.Collider_rectangle.Width / 2f);
            float selfCy = Collider_rectangle.Y + (Collider_rectangle.Height / 2f);
            float otherCy = other.Collider_rectangle.Y + (other.Collider_rectangle.Height / 2f);
            // 穿透更浅的轴优先推开（经典最小穿透分离）
            if (overlap.Width < overlap.Height)
            {
                if (selfCx < otherCx)
                {
                    // 自身在方块左侧 => 自身右边缘扎进去了，往左推
                    info.Side = HitSide.Right;
                    info.PushX = -overlap.Width;
                }
                else
                {
                    // 自身左侧顶到方块右壁，往右推
                    info.Side = HitSide.Left;
                    info.PushX = overlap.Width;
                }
            }
            else
            {
                if (selfCy < otherCy)
                {
                    // 自身在方块上方 => 脚踩到平台顶面，往上推（Y 减小）
                    info.Side = HitSide.Bottom;
                    info.PushY = -overlap.Height;
                }
                else
                {
                    // 头顶撞天花板，往下推（Y 增大）
                    info.Side = HitSide.Top;
                    info.PushY = overlap.Height;
                }
            }
            return info;
        }
    }
}
