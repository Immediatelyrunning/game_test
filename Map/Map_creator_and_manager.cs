using game_test.Character_file;
using game_test.Physics_2D;
using System.Numerics;
namespace game_test.Map
{
    /// <summary>
    /// 地图生成器 / 区块群管理器（Physics2D 接入版）。
    ///
    /// 【改动】
    ///  · 去掉 : Base_class 与 override Update —— 原来它每帧被 runner 调度并读
    ///    character.Position，而该值由物理 worker 写，属于跨线程读写竞争。
    ///    现在改由 PhysicsWorld2D.BeforeStep 显式调 SyncAround(刚体质心)，
    ///    全部发生在同一个物理 worker 线程上，且可安全 Add/Remove 刚体。
    ///  · 围绕角色加载改成【带滞回的区块群】：内圈 3×3 加载，外圈 5×5 之外才卸载，
    ///    角色在区块边界来回挪动不会反复 Load/Unload、不会反复建/删 Bitmap 和刚体。
    ///  · 只加载不卸载的历史问题一并修掉：走远后旧区块及其刚体、Bitmap 都会释放。
    /// </summary>
    internal class Map_creator_and_manager
    {
        readonly Physics_world_2D? world;

        int map_width_block = 2;
        int map_height_block = 2;

        /// <summary>进入这个半径就加载（3×3）</summary>
        public int LoadRadius = 1;
        /// <summary>离开这个半径才卸载（5×5），比 LoadRadius 大即形成滞回</summary>
        public int KeepRadius = 2;

        public Block Block_justnow;
        /// <summary>角色所在的区块（不再用带副作用的 setter）</summary>
        public Block Block_now { get; private set; } = new(0, 0);
        public List<Block> blocks_around_character = new();
        public Vector2 map_size = new(0, 0);
        public readonly Dictionary<(int x, int y), Block> blocks = new();

        /// <summary>当前已加载的区块索引，用于增量卸载。</summary>
        readonly HashSet<(int x, int y)> active = new();
        /// <summary>上次同步时的中心区块索引：没跨区块就直接返回，每帧几乎零开销。</summary>
        (int x, int y)? lastCenter = null;
        public int LoadedBlockCount => active.Count;

        public Map_creator_and_manager(int width, int height,
                                       Physics_world_2D? world = null)
        {
            map_width_block = width;
            map_height_block = height;
            this.world = world;
            Block_now.World = world;
            // 不在构造里 Load_block()：由 SyncAround 统一做首次加载，
            // 保证「进 blocks 字典」和「登记刚体」始终成对发生。
            Create_blocks();
        }

        public static (int X, int Y) Block_index(Vector2 p) =>
            ((int)Math.Floor(p.X / Block.x), (int)Math.Floor(p.Y / Block.y));

        public void Create_blocks()
        {
            for (int x = 0; x < map_width_block; x++)
                for (int y = 0; y < map_height_block; y++)
                {
                    if (x == 0 && y == 0)
                    {
                        Block_now.World = world;
                        blocks.Add((0, 0), Block_now);
                        continue;
                    }
                    var block = new Block(x, y) { World = world };
                    blocks.Add((x, y), block);
                }
            map_size = new(Block.x * map_width_block, Block.y * map_height_block);
        }

        /// <summary>
        /// 帧首同步：由 PhysicsWorld2D.BeforeStep 调用，传【刚体质心】而不是 Character.Position。
        /// 只处理「索引变化」，中心没跨区块时几乎零开销。
        /// </summary>
        public void SyncAround(Vector2 worldPos)
        {
            var (cx, cy) = Block_index(worldPos);
            if (lastCenter.HasValue && lastCenter.Value.x == cx && lastCenter.Value.y == cy)
                return;                                    // 中心没跨区块，整帧零开销
            lastCenter = (cx, cy);

            // ① 卸载：离开 KeepRadius 的已加载区块（先移除刚体再 Clear）
            if (active.Count > 0)
            {
                var toUnload = new List<(int, int)>();
                foreach (var idx in active)
                    if (Math.Abs(idx.x - cx) > KeepRadius || Math.Abs(idx.y - cy) > KeepRadius)
                        toUnload.Add(idx);
                foreach (var idx in toUnload)
                {
                    if (blocks.TryGetValue(idx, out var b)) b.Unload();
                    active.Remove(idx);
                }
            }

            // ② 加载：进入 LoadRadius 且字典里存在的区块
            for (int x = cx - LoadRadius; x <= cx + LoadRadius; x++)
                for (int y = cy - LoadRadius; y <= cy + LoadRadius; y++)
                {
                    if (!blocks.TryGetValue((x, y), out var b)) continue;   // 地图边界外不生成
                    if (active.Contains((x, y))) continue;
                    b.Load_block();                                        // 内部顺带登记 10 个 StaticBody2
                    active.Add((x, y));
                }

            // ③ 角色所在区块 + 周围列表（渲染 / 调试用）
            var now = Get_where_block(worldPos);
            if (!ReferenceEquals(now, Block_now))
            {
                Block_justnow = Block_now;
                Block_now = now;
            }
            RebuildAroundList();
        }

        void RebuildAroundList()
        {
            blocks_around_character.Clear();
            foreach (var idx in active)
                if (blocks.TryGetValue(idx, out var b)) blocks_around_character.Add(b);
        }

        /// <summary>找不到就返回当前区块（地图外不切换），避免角色越界时黏在错误区块上抖动。</summary>
        public Block Get_where_block(Vector2 point) =>
            blocks.TryGetValue(Block_index(point), out var block) ? block : Block_now;
    }
}
