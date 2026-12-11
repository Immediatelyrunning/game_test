using System.Numerics;
using game_test.Physics_2D;

namespace game_test.Item
{
    public class Base_block
    {
        public static float width = 300;
        public static float height = 20;
        public Vector2 position;
        public Collider Collider;

        /// <summary>
        /// 【Physics2D 接入】这个方块对应的刚性静止体。
        /// 由 Block.Load_block() 生成时直接登记进 PhysicsWorld2D，
        /// Block.Unload() 时自动移除，两边永远同步。
        /// </summary>
        public Body2? PhysicsBody { get; set; }

        public Bitmap body_pic = new Bitmap((int)width, (int)height);
        void Draw_platform()
        {
            using (Graphics g = Graphics.FromImage(body_pic))
            {
                g.Clear(Color.Black);
            }
        }
        public Base_block(float X, float Y)
        {
            position = new Vector2(X, Y);
            Collider = new Collider(position, width, height);
            Draw_platform();
        }
    }
}
