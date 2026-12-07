using game_test.Base_class_floder;
using game_test.Item;
using System.Numerics;
namespace game_test.Map
{
    /// <summary>
    /// 区块，加载的最小单位
    /// 可用多线程进行更新
    /// </summary>
    public class Block
    {
        public string Name => $"Block({Index.X},{Index.Y})";
        /// <summary>
        /// 区块矩形
        /// </summary>
        public RectangleF Block_restangle;
        /// <summary>
        /// 储存着该区块内的方块
        /// </summary>
        public Dictionary<Vector2, Base_block> blocks = new(200);
        /// <summary>
        /// 区块左上角的点
        /// </summary>
        public Vector2 Point_upleft => new(Index.X * x, Index.Y * y);
        /// <summary>
        /// 区块右下角的点
        /// </summary>
        public Vector2 Point_downright => new Vector2(Point_upleft.X + x, Point_upleft.Y + y);
        public const int x = 1024;
        public const int y = 1024;
        /// <summary>
        /// 创建区块
        /// </summary>
        /// <param name="point">区块坐标，左上角的点</param>
        /// <summary>区块整数索引，支持负数</summary>
        public readonly (int X, int Y) Index;
        public bool Loaded { get; private set; }
        /// <summary>
        /// 构造函数 
        /// </summary>
        /// <param name="bx"></param>
        /// <param name="by"></param>
        public Block(int bx, int by)
        {
            Index = (bx, by);
            Block_restangle = new(bx*x,by*y,x,y);
        }

        public void Load_block()
        {
            if (Loaded) return;
            // 用索引做种子：确定性生成，来回走地形不变
            var random = new Random(HashCode.Combine(Index.X, Index.Y));
            for (int i = 0; i < 10; i++)
            {
                float X = ((float)random.NextDouble() * x) + Point_upleft.X;
                float Y = ((float)random.NextDouble() * y) + Point_upleft.Y;
                Base_block block = new(X, Y);
                if (!blocks.TryAdd(new(X, Y), block))
                {
                    throw new Exception($"创建方块{(X, Y)}失败");
                }
            }
            Loaded = true;
        }
        public void Unload() { blocks.Clear(); Loaded = false; }
        public bool Intersects(float l, float t, float r, float b)
            => Point_upleft.X < r && Point_downright.X > l
            && Point_upleft.Y < b && Point_downright.Y > t;
    }
}
