using System.Numerics;
using game_test.Physics_2D;
using game_test.Item;

namespace game_test.Map
{
    /// <summary>区块，加载的最小单位。所有方块吸附到 32px 网格。</summary>
    public class Block
    {
        public const int Tile = 32;
        public const int x = 1024;
        public const int y = 1024;
        public const int Cols = x / Tile;   // 32
        public const int Rows = y / Tile;   // 32

        public string Name => $"Block({Index.X},{Index.Y})";
        public RectangleF Block_rectangle;   // 建议改名 Block_rectangle

        /// <summary>键 = 块内局部格 (lx,ly)；值 = 该格的类型规格（位置由格号算，不存冗余字段）。</summary>
        public Dictionary<(int, int), Block_spec> blocks = new(Cols * Rows);

        /// <summary>合并后的刚体统一由区块持有（Base_block 是 struct，存进字典就是副本）。</summary>
        private readonly List<Body2> _bodies = new();

        public Vector2 Point_upleft => new(Index.X * x, Index.Y * y);
        public Vector2 Point_downright => new Vector2(Point_upleft.X + x, Point_upleft.Y + y);
        public readonly (int X, int Y) Index;
        public bool Loaded { get; private set; }

        /// <summary>由 Map_creator_and_manager 注入；为 null 时退化为纯地形数据（可独立单测）。</summary>
        public Physics_world_2D? World { get; set; }

        public Block(int bx, int by)
        {
            Index = (bx, by);
            Block_rectangle = new(bx * x, by * y, x, y);
        }
        /// <summary>局部格 → 世界像素。bx*1024 + lx*32 必然是 32 的整数倍。</summary>
        public Vector2 CellToWorld(int lx, int ly)
            => new(Point_upleft.X + (lx * Tile), Point_upleft.Y + (ly * Tile));

        /// <summary>世界像素 → 局部格；Floor 保证负坐标不偏一格。</summary>
        public (int Lx, int Ly) WorldToCell(float px, float py)
            => ((int)MathF.Floor((px - Point_upleft.X) / Tile),
                (int)MathF.Floor((py - Point_upleft.Y) / Tile));

        public bool TryGet(int lx, int ly, out Block_spec b)
            => blocks.TryGetValue((lx, ly), out b);

        // ===== 生成：随机的是格号，不是像素 =====
        public void Load_block()
        {
            if (Loaded) return;
            // 不做地形，种子按区块索引即可：同一区块重载结果完全一致
            var random = new Random(HashCode.Combine(Index.X, Index.Y));

            FillByRuns(random);      // 想改成纯随机撒格，换成 FillByCells(random)

            if (World != null) MergeBodies();
            Loaded = true;
        }

        void FillByCells(Random random, double density = 0.18)
        {
            for (int ly = 0; ly < Rows; ly++)
                for (int lx = 0; lx < Cols; lx++)
                {
                    if (random.NextDouble() >= density) continue;
                    AddCell(lx, ly, (Block_type)random.Next(0, 3));
                }
        }

        /// <summary>随机水平短段：更接近岩层/平台，也让按行合并真正生效。
        /// 注意：多个短段可能落在同一行且区间重叠，AddCell 采用"后写覆盖"语义。</summary>
        void FillByRuns(Random random, int runCount = 64, int maxLen = 6)
        {
            for (int i = 0; i < runCount; i++)
            {
                int ly = random.Next(0, Rows);
                int len = random.Next(1, maxLen + 1);
                int start = random.Next(0, Cols - len + 1);
                Block_type t = (Block_type)random.Next(0, 4);
                for (int k = 0; k < len; k++)
                {
                    AddCell(start + k, ly, t);
                }
            }
        }

        void AddCell(int lx, int ly, Block_type t)
        {
            // ★ 吸附点：格号 (lx,ly) 本身就是离散坐标，
            //   像素位置由 CellToWorld 在 Draw / AddMergedBody 时唯一推导，不在字典里存 Position。
            //   FillByRuns 的短段会重叠，所以用索引器覆盖，而不是 TryAdd + 抛异常。
            blocks[(lx, ly)] = Block_spec.Of(t);
        }
        // ===== 按行合并：一段连续同类型格 = 一个 StaticBody2 =====
        public void MergeBodies()
        {
            if (World == null) return;
            ClearBodies();

            for (int ly = 0; ly < Rows; ly++)
            {
                int start = -1;
                Block_type seg = default;

                for (int lx = 0; lx <= Cols; lx++)      // 多跑一格收尾
                {
                    bool has = false;
                    Block_type t = default(Block_type);
                    if (lx < Cols && blocks.TryGetValue((lx, ly), out var cur))
                    {
                        has = true;
                        t = cur.Type;
                    }
                    if (start >= 0 && (!has || t != seg))
                    {
                        AddMergedBody(ly, start, lx, seg);   // [start, lx)
                        start = -1;
                    }
                    // ★ 收尾后必须立刻开新段，否则类型交界处会吞掉一格
                    if (has && start < 0) { start = lx; seg = t; }
                }
            }
        }
        /// <summary>
        /// 这个合并只是横向合并同一类型的方块
        /// </summary>
        /// <param name="ly"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="t"></param>
        void AddMergedBody(int ly, int start, int end, Block_type t)
        {
            var p = CellToWorld(start, ly);
            var rect = new RectangleF(p.X, p.Y, (end - start) * Tile, Tile);
            // StaticBody2(Vector2 pos) 不带尺寸；World.AddStaticRect 才是把矩形登记成刚体的入口。
            // 传一个 (n*32)×32 的大矩形 → 世界只创建 1 个 StaticBody2，而不是 n 个。
            var body = World!.AddStaticRect(rect, Block_spec.Of(t).Material);
            body.Tag = Block_spec.Of(t);   // 让渲染层能取到贴图
            _bodies.Add(body);
        }

        void ClearBodies()
        {
            if (World != null)
                foreach (var b in _bodies) World.Remove(b);
            _bodies.Clear();
        }

        public void Unload()
        {
            ClearBodies();     // ★ 从 _bodies 移除；原来遍历字典里的 struct 副本，PhysicsBody 永远是 null
            blocks.Clear();
            Loaded = false;
        }

        /// <summary>挖掉/放置后调用：改 blocks 再重建该区块刚体。</summary>
        public void SetCell(int lx, int ly, Block_type? t)
        {
            if (t == null) blocks.Remove((lx, ly));
            else blocks[(lx, ly)] = Block_spec.Of(t.Value);
            if (World != null) MergeBodies();
        }

        /// <summary>只画视野内格子；贴图来自静态规格表，不依赖 body.Tag。
        /// 与 Game_form 的平铺版二选一启用，别两边都画。</summary>
        public void Draw(Graphics g, RectangleF view)
        {
            // 贴图 16×16、网格 32×32 时，DrawImageUnscaled 只填左上角 1/4。
            // 放大到整格 + 最近邻，保持像素风；画完恢复 Graphics 状态。
            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode   = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            try
            {
                foreach (var kv in blocks)
                {
                    var (lx, ly) = kv.Key;
                    var p = CellToWorld(lx, ly);
                    if (p.X > view.Right || p.X + Tile < view.Left
                     || p.Y > view.Bottom || p.Y + Tile < view.Top) continue;
                    g.DrawImage(kv.Value.Picture, (int)p.X, (int)p.Y, Tile, Tile);
                }
            }
            finally
            {
                g.InterpolationMode = oldInterp;
                g.PixelOffsetMode   = oldOffset;
            }
        }

        public bool Intersects(float l, float t, float r, float b)
            => Point_upleft.X < r && Point_downright.X > l
            && Point_upleft.Y < b && Point_downright.Y > t;
    }

    /// <summary>挂在一个合并刚体上的段信息，供调试/渲染层取用。</summary>
    public sealed class BlockSegment
    {
        public int ChunkX { get; }
        public int ChunkY { get; }
        public int Lx { get; }
        public int Ly { get; }
        public int Length { get; }
        public Block_type Type { get; }
        public BlockSegment(int cx, int cy, int lx, int ly, int len, Block_type type)
            => (ChunkX, ChunkY, Lx, Ly, Length, Type) = (cx, cy, lx, ly, len, type);
        public override string ToString()
            => $"Chunk({ChunkX},{ChunkY}) row {Ly}: [{Lx},{Lx + Length}) {Type}";
    }
}
