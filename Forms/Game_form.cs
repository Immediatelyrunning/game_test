using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using game_test.Character_file;
using game_test.Item;
using game_test.Main;
using game_test.Map;
using game_test.Physics_2D;

namespace game_test.Forms
{
    /// <summary>
    /// 纯渲染窗口（Physics2D 接入版）：不做任何逻辑，只负责「摄像机变换 + 绘制」。
    /// 静止体 / 动力学体都从 PhysicsWorld2D.Bodies 读，区块加载卸载自动反映到画面上。
    /// 相机由 Main_play 在 physics_world.AfterStep 里 BeginInvoke 驱动，不在 runner 里并行读。
    /// </summary>
    public partial class Game_form : Form
    {
        readonly Camera _camera = new Camera();
        readonly Main_play _game;
        static readonly Brush SkyBrush = new SolidBrush(Color.DarkGray);
        static readonly Brush HeroBrush = new SolidBrush(Color.RoyalBlue);
        static readonly Brush DynBrush = new SolidBrush(Color.FromArgb(230, 145, 60));
        static readonly Brush SleepBrush = new SolidBrush(Color.FromArgb(120, 130, 145));
        static readonly Brush WallBrush = new SolidBrush(Color.Red);
        static readonly Pen HeroPen = new Pen(Color.Black, 2f);
        static readonly Pen BodyPen = new Pen(Color.FromArgb(60, 30, 10), 1.5f);

        public Game_form(Main_play game)
        {
            _game = game;
            ClientSize = new Size(1280, 720);
            StartPosition = FormStartPosition.CenterScreen;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.Opaque, true);
            DoubleBuffered = true;
            KeyPreview = true;
        }
        public PointF Camera_speed = new(120,120);
        public void UpdateCamera(float dt)
        {
            var hero = _game.Character;
            _camera.Follow(
                new RectangleF(hero.Position.X, hero.Position.Y, Character.Width, Character.Height),
                Camera_speed,
                ClientSize,
                new SizeF(_game.map_creator_and_manager.map_size),
                dt);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.FillRectangle(SkyBrush, ClientRectangle);     // ① 屏幕层，不受摄像机影响
            var saved = g.Save();
            try
            {
                g.Transform = _camera.GetMatrix();          // ② 世界层
                DrawVisibleBlocks(g);
                DrawDynamicBodies(g);
                DrawHero(g);
            }
            finally { g.Restore(saved); }                  // ③ 回到屏幕空间
            DrawHud(g);                                    // ④ UI 层
        }

        /// <summary>静态体：body.Rect 是登记时的 RectangleF，合并后是 n*32 宽，必须按格平铺贴图。</summary>
        void DrawVisibleBlocks(Graphics g)
        {
            var view = RectangleF.Inflate(_camera.View, 64, 64);
            var bodies = _game.physics_world.Bodies.ToArray();

            // 贴图可能是 16×16 而网格是 32×32；最近邻放大到整格，像素风不模糊。
            // 画完恢复状态，别污染后面的 DrawDynamicBodies / DrawHero。
            var oldInterp = g.InterpolationMode;
            var oldOffset = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode   = PixelOffsetMode.Half;
            try
            {
                foreach (var body in bodies)
                {
                    if (body.Type != BodyType2.Static) continue;
                    var rc = body.Rect;
                    if (!rc.IntersectsWith(view)) continue;

                    if (body.Tag is Block_spec b && b.Picture != null)
                    {
                        // ★ 合并把 n 个格子合成 1 个刚体，rc.Width == n * Tile。
                        //   原来只 DrawImageUnscaled 一次 → 只剩左上角一小块，段内其余全露背景，
                        //   看上去就是"贴图不连续"。按格平铺，一格一张，段内无缝。
                        int cols = Math.Max(1, (int)Math.Round(rc.Width / Block.Tile));
                        for (int i = 0; i < cols; i++)
                            g.DrawImage(b.Picture,
                                        (int)rc.X + i * Block.Tile,
                                        (int)rc.Y,
                                        Block.Tile, Block.Tile);
                    }
                    else
                        g.FillRectangle(WallBrush, rc);      // 四面边界墙
                }
            }
            finally
            {
                g.InterpolationMode = oldInterp;
                g.PixelOffsetMode   = oldOffset;
            }
        }

        /// <summary>动力学体：跳过角色（它由 DrawHero 画）；有旋转时用精确四角。</summary>
        void DrawDynamicBodies(Graphics g)
        {
            var view = RectangleF.Inflate(_camera.View, 32, 32);
            var bodies = _game.physics_world.Bodies.ToArray();
            foreach (var body in bodies)
            {
                if (!body.IsDynamic || ReferenceEquals(body, _game.HeroBody)) continue;
                var rc = body.Rect;
                if (!rc.IntersectsWith(view)) continue;

                Brush fill = body.Awake ? DynBrush : SleepBrush;
                if (body.HasRectangle && Math.Abs(body.Angle) > 0.001f)
                {
                    var corners = ((RectangleFShape)body.Shapes[0]).WorldCorners;
                    g.FillPolygon(fill, corners);
                    g.DrawPolygon(BodyPen, corners);
                }
                else
                {
                    g.FillRectangle(fill, rc);
                    g.DrawRectangle(BodyPen, rc.X, rc.Y, rc.Width, rc.Height);
                }
            }
        }

        void DrawHero(Graphics g)
        {
            var hero = _game.Character;
            var rc = new RectangleF(hero.Position.X, hero.Position.Y, Character.Width, Character.Height);
            // Character.Position 仍是左上角；刚体 Position 是质心，别混。
            if (hero.body != null)
                g.DrawImageUnscaled(hero.body, (int)hero.Position.X, (int)hero.Position.Y);
            else
                g.FillRectangle(HeroBrush, rc);
            g.DrawRectangle(HeroPen, rc.X, rc.Y, rc.Width, rc.Height);
        }

        void DrawHud(Graphics g)
        {
            var hero = _game.Character;
            var pw = _game.physics_world;
            string s = $"Pos   {hero.Position.X,7:F1} , {hero.Position.Y,7:F1}\n" +
                       $"Vel   {hero.Velocity.X,7:F1} , {hero.Velocity.Y,7:F1}  (px/s)\n" +
                       $"Grounded {hero.Grounded}   Zoom {_camera.Zoom:F2}\n" +
                       $"HP    {hero.Health:F0}/{hero.Max_health:F0}   Lv.{hero.Level}\n" +
                       $"Bodies {pw.Bodies.Count}   区块已加载 {_game.map_creator_and_manager.LoadedBlockCount},{_game.map_creator_and_manager.Block_now.Name}\n  " +
                       $"α {pw.Alpha:F2}   G {pw.Gravity.Y:F0}";
            g.DrawString(s, Font, Brushes.Black, 12, 12);
        }

        public PointF ScreenToWorld(Point screen) => _camera.ScreenToWorld(screen);
        public void ZoomBy(float delta)
        {
            _camera.Zoom = Math.Clamp(_camera.Zoom + delta, 0.25f, 4f);
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ZoomBy(e.Delta > 0 ? 0.1f : -0.1f);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _camera.Dispose();
            base.OnFormClosed(e);
        }
    }
}
