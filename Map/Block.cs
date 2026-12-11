using System.Numerics;
using game_test.Physics_2D;
namespace game_test.Map
{
    public enum Block_type { Platform, Wall }
    public struct Base_block_type
    {
        public Block_type type;
        public Vector2 Position;
        public RectangleF Block_rectangle;
        public Base_block_type(float x, float y, Block_type block_Type)
        {
            Position = new(x, y);
            Block_rectangle = new(Position.X, Position.Y, 32, 32);
            type = block_Type;
        }
        public Base_block_type(Vector2 vector2, Block_type block_Type)
        {
            Position = new(vector2.X, vector2.Y);
            Block_rectangle = new(Position.X, Position.Y, 32, 32);
            type = block_Type;
        }
    }
    /// <summary>
    /// 区块，加载的最小单位。
    /// 【Physics2D 接入】Load_block() 生成每个 Base_block 时，直接用它的
    /// Collider.Collider_rectangle（RectangleF）登记一个 StaticBody2；
    /// Unload() 先移除全部刚体再 blocks.Clear()，绝不留看不见的墙。
    /// </summary>
    public class Block
    {
        public string Name => $"Block({Index.X},{Index.Y})";
        public RectangleF Block_restangle;
        public Dictionary<Vector2, Item.Base_block> blocks = new(200);
        public Vector2 Point_upleft => new(Index.X * x, Index.Y * y);
        public Vector2 Point_downright => new Vector2(Point_upleft.X + x, Point_upleft.Y + y);
        public const int x = 1024;
        public const int y = 1024;
        public readonly (int X, int Y) Index;
        public bool Loaded { get; private set; }

        /// <summary>由 Map_creator_and_manager 注入；为 null 时退化为纯地形数据（可独立单测）。</summary>
        public Physics_world_2D? World { get; set; }

        public Block(int bx, int by)
        {
            Index = (bx, by);
            Block_restangle = new(bx * x, by * y, x, y);
        }

        public void Load_block()
        {
            if (Loaded) return;
            var random = new Random(HashCode.Combine(Index.X, Index.Y));
            for (int i = 0; i < 10; i++)
            {
                float X = ((float)random.NextDouble() * x) + Point_upleft.X;
                float Y = ((float)random.NextDouble() * y) + Point_upleft.Y;
                Item.Base_block block = new(X, Y);
                if (!blocks.TryAdd(new(X, Y), block))
                    throw new Exception($"创建方块{(X, Y)}失败");

                // ★ 生成即成为刚性物理体：RectangleF 直接喂给世界
                if (World != null)
                {
                    var body = World.AddStaticRect(block.Collider.Collider_rectangle, Material2.Ground);
                    body.Tag = block;                 // 渲染层用 Tag 取回 body_pic
                    block.PhysicsBody = body;
                }
            }
            Loaded = true;
        }

        public void Unload()
        {
            // 必须先移除再 Clear，否则刚体会留在世界里变成看不见的墙
            foreach (var b in blocks.Values)
            {
                if (b.PhysicsBody == null) continue;
                World?.Remove(b.PhysicsBody);
                b.PhysicsBody = null;
            }
            blocks.Clear();
            Loaded = false;
        }

        public bool Intersects(float l, float t, float r, float b)
            => Point_upleft.X < r && Point_downright.X > l
            && Point_upleft.Y < b && Point_downright.Y > t;
    }
}
