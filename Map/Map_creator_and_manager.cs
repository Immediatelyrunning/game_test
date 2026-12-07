using game_test.Base_class_floder;
using game_test.Character_file;
using System.Numerics;
namespace game_test.Map
{
    /// <summary>
    /// 地图生成器,管理器
    /// </summary>
    internal class Map_creator_and_manager : Base_class
    {
        Character character;
        /// <summary>
        /// 地图宽度
        /// </summary>
        int map_width_block = 2;
        /// <summary>
        /// 地图高度
        /// </summary>
        int map_height_block = 2;
        public Block Block_justnow;
        /// <summary>
        /// 角色所在的区块
        /// </summary>
        public Block Block_now//如果角色移动到新的区块就触发事件
        {
            get;
            private set
            {
                if (EqualityComparer<Block>.Default.Equals(field, value))
                {
                    return;
                }
                Block_justnow = field;
                field = value;
                Block_changed_load.Invoke(value);
            }
        } = new(0, 0);
        public List<Block> blocks_around_character = new();
        Action<Block> Block_changed_load;
        public Vector2 map_size = new(0, 0);
        void OnBlock_changed(Block block)
        {
            if (!block.Loaded)
            {
                block.Load_block();
            }
            Update_blocks_around_character();
        }
        void Update_blocks_around_character()
        {
            blocks_around_character.Clear();
            for (int x = Block_now.Index.X - 2; x <= Block_now.Index.X + 2; x++)
            {
                for (int y = Block_now.Index.Y - 2; y <= Block_now.Index.Y + 2; y++)
                {
                    if (blocks.TryGetValue((x, y), out var block))
                    {
                        blocks_around_character.Add(block);
                    }
                }
            }
        }
        /// <summary>
        /// 创建地图生成器
        /// </summary>
        /// <param name="width">区块宽度</param>
        /// <param name="height">区块高度</param>
        /// <param name="character">对角色的引用</param>
        public Map_creator_and_manager(int width, int height, Character character)
        {
            map_width_block = width;
            map_height_block = height;
            this.character = character;
            Block_changed_load += OnBlock_changed;
            Create_blocks();
            Block_now.Load_block();
        }
        public override void Update(float Deltatime)
        {
            base.Update(Deltatime);
            Block_now = Get_where_block(character.Position);
            //MessageBox.Show("woking");
        }
        /// <summary>
        /// 根据坐标获得区块索引
        /// </summary>
        /// <param name="p">世界坐标</param>
        /// <returns></returns>
        public static (int X, int Y) Block_index(Vector2 p) => ((int)Math.Floor(p.X / Block.x), (int)Math.Floor(p.Y / Block.y));
        /// <summary>
        /// 区块管理，区块索引
        /// </summary>
        public readonly Dictionary<(int x, int y), Block> blocks = new();
        public void Create_blocks()
        {
            //创建区块
            for (int x = 0; x < map_width_block; x++)
            {
                for (int y = 0; y < map_height_block; y++)
                {
                    Vector2 point = new Vector2(x * Block.x, y * Block.y);
                    Vector2 size = new Vector2(Block.x, Block.y);
                    if (x == 0 && y == 0)
                    {
                        blocks.Add((0, 0), Block_now);
                        continue;
                    }
                    Block block = new Block(x, y);
                    blocks.Add((x, y), block);
                }
            }
            map_size = new(Block.x * map_width_block, Block.y * map_height_block);
        }
        /// <summary>
        /// 获取点所在的区块
        /// 如果找不到就使用默认区块(0,0)
        /// </summary>
        /// <param name="point">世界坐标</param>
        /// <returns>该点所在的区块</returns>
        public Block Get_where_block(Vector2 point) => blocks.TryGetValue(Block_index(point), out var block) ? block : Block_now;
    }
}
