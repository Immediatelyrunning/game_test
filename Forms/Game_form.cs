using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using System.Windows.Forms;
using game_test.Character_file;
using game_test.Main;
using game_test.Map;

namespace game_test.Forms
{
    /// <summary>
    /// 纯渲染窗口：不做任何逻辑，只负责"摄像机变换 + 绘制"。
    /// 逻辑线程只改数据（Position / Velocity），渲染线程只读。
    /// </summary>
    public partial class Game_form : Form
    {
        readonly Camera _camera = new Camera();
        readonly Main_play _game;
        // 天空/背景画刷，复用（OnPaint 里禁止 new 画笔）
        static readonly Brush SkyBrush = new SolidBrush(Color.FromArgb(255,255,255));
        static readonly Brush HeroBrush = new SolidBrush(Color.RoyalBlue);
        static readonly Pen HeroPen = new Pen(Color.White, 2f);
        public Game_form(Main_play game)
        {
            _game = game;
            
            ClientSize = new Size(1280, 720);
            StartPosition = FormStartPosition.CenterScreen;

            // 关键：自己全权绘制，不靠子控件，彻底消除闪烁
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.Opaque, true);
            DoubleBuffered = true;

            KeyPreview = true;
        }
        /// <summary>把摄像机对准角色。由逻辑循环每帧调用。</summary>
        public void UpdateCamera(float dt)
        {
            var hero = _game.Character;
            _camera.Follow(
                new RectangleF(hero.Position.X, hero.Position.Y, Character.Width, Character.Height),
                new PointF(hero.Velocity.X, hero.Velocity.Y),
                ClientSize,
                new SizeF(_game.map_creator_and_manager.map_size),
                dt);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            // ① 背景写在变换之前：不受摄像机影响
            g.FillRectangle(SkyBrush, ClientRectangle);
            var saved = g.Save();
            try
            {
                // ② 世界层：套摄像机矩阵，之后全部用世界坐标画
                g.Transform = _camera.GetMatrix();
                // 只对可视区域取方块，几百个方块也只画十几个
                DrawVisibleBlocks(g);
                DrawHero(g);
            }
            finally
            {
                g.Restore(saved); // ③ 回到屏幕空间
            }
            // ④ UI 层：屏幕坐标，不随镜头动
            DrawHud(g);
        }
        void DrawVisibleBlocks(Graphics g)
        {
            // 视口外扩 1 格余量，避免边缘抖动时露边
            var view = RectangleF.Inflate(_camera.View, 64, 64);

            foreach (var kv in _game.blocks)
            {
                var b = kv.Value;
                // 快速剔除：不在视野内直接跳过（这一步比画本身贵不了多少，但省下的是 GDI 调用）
                var rc = new RectangleF(b.position.X, b.position.Y, b.Collider.Width, b.Collider.Height);
                if (!rc.IntersectsWith(view)) continue;

                if (b.body_pic != null)
                    g.DrawImageUnscaled(b.body_pic, (int)b.position.X, (int)b.position.Y);
                else
                    g.FillRectangle(Brushes.DarkSlateGray, rc);
            }
        }
        void DrawHero(Graphics g)
        {
            var hero = _game.Character;
            var rc = new RectangleF(hero.Position.X, hero.Position.Y, Character.Width, Character.Height);

            if (hero.body != null)
                g.DrawImageUnscaled(hero.body, (int)hero.Position.X, (int)hero.Position.Y);
            else
                g.FillRectangle(HeroBrush, rc);

            g.DrawRectangle(HeroPen, rc.X, rc.Y, rc.Width, rc.Height);
        }
        void DrawHud(Graphics g)
        {
            var hero = _game.Character;
            string s = $"Pos  {hero.Position.X,7:F1} , {hero.Position.Y,7:F1}\n" +
                       $"Vel  {hero.Velocity.X,7:F2} , {hero.Velocity.Y,7:F2}\n" +
                       $"Zoom {_camera.Zoom:F2}   View {_camera.View.Width:F0}x{_camera.View.Height:F0}\n" +
                       $"HP   {hero.Health:F0}/{hero.Max_health:F0}   Lv.{hero.Level}";

            g.DrawString(s, Font, Brushes.Black, 12, 12);
        }
        /// <summary>世界坐标 → 屏幕坐标（鼠标点选、放置方块时用）</summary>
        public PointF ScreenToWorld(Point screen) => _camera.ScreenToWorld(screen);
        public void ZoomBy(float delta)
        {
            _camera.Zoom = Math.Clamp(_camera.Zoom + delta, 0.25f, 4f);
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ZoomBy(e.Delta > 0 ? 0.1f : -0.1f); // 滚轮缩放
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _camera.Dispose(); // Matrix 是非托管资源，必须释放
            base.OnFormClosed(e);
        }
    }
}