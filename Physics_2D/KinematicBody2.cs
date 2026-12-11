#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 运动学体：移动平台 / 门。脚本改 Position，能挡住 Dynamic，但不受力、不被引擎推走。
    /// 要「带走」平台上的人，除了 MoveTo 还要同时设置 Velocity（摩擦求解会读它）。
    /// </summary>
    public sealed class KinematicBody2 : Body2
    {
        public KinematicBody2(Vector2 pos, float angle = 0f) : base(pos, angle, BodyType2.Kinematic) { }
        public void MoveTo(Vector2 p, float a)
        {
            Position = p; Angle = a; UpdateTransform();
            if (World == null) return;
            foreach (var other in World.Bodies)
                if (other.IsDynamic && other.FatAabb.Overlaps(FatAabb)) other.Wake();
        }
    }
}
