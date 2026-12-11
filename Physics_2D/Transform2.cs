#nullable enable
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>刚体位姿：质心世界坐标 + 旋转角（弧度，顺时针为正）。</summary>
    public readonly struct Transform2
    {
        public readonly Vector2 Position;
        public readonly float Angle;
        public Transform2(Vector2 p, float a) { Position = p; Angle = a; }
        public Vector2 ToWorld(Vector2 local) => V2.Rotate(local, Angle) + Position;
        public Vector2 ToLocal(Vector2 world) => V2.Rotate(world - Position, -Angle);
    }
}
