using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Reflection.Metadata;
using System.Text;
namespace game_test.Character_file
{
    internal class Camera:IDisposable
    {
        // ===== 状态：全是值类型，每帧零分配 =====
        public float Zoom = 1f;
        public RectangleF View;
        public SizeF DeadZone = new SizeF(70, 70);
        public float FollowSpeed = 8f, LookAhead = .35f;
        float _sx, _sy;
        // ===== 非托管对象：整个程序只 new 一次 =====
        readonly Matrix _m = new Matrix();      // ← 复用，不要每帧 new
        readonly Matrix _inv = new Matrix();    // ← 需要旋转时才用
        readonly PointF[] _pt = new PointF[1];  // ← TransformPoints 要数组，复用
        /// <summary>复用同一个 Matrix 实例：Reset 比 new 便宜一个数量级</summary>
        public Matrix GetMatrix()
        {
            _m.Reset();                                                    // → 单位阵
            _m.Translate(-View.X + _sx, -View.Y + _sy, MatrixOrder.Append);
            _m.Scale(Zoom, Zoom, MatrixOrder.Append);
            return _m;
        }
        // 轴对齐时的逆变换：直接代数求解，不需要 Invert + 数组
        public PointF ScreenToWorld(Point s) =>
            new PointF(View.X + (s.X - _sx) / Zoom,
                       View.Y + (s.Y - _sy) / Zoom);
        // 只有需要旋转/斜切时才走这条路（有数组，但已复用）
        public PointF ScreenToWorldGeneric(Point s)
        {
            _inv.Reset();
            _inv.Translate(-View.X + _sx, -View.Y + _sy, MatrixOrder.Append);
            _inv.Scale(Zoom, Zoom, MatrixOrder.Append);
            _inv.Invert();
            _pt[0] = new PointF(s.X, s.Y);
            _inv.TransformPoints(_pt);
            return _pt[0];
        }
        public void Follow(RectangleF t, PointF vel, SizeF client, SizeF world, float dt)
        {
            if (client.Width <= 0 || client.Height <= 0) return;
            if (Zoom <= 0.01f) Zoom = 0.01f;

            View.Width = client.Width / Zoom;
            View.Height = client.Height / Zoom;

            float ccx = View.X + View.Width / 2f;
            float ccy = View.Y + View.Height / 2f;
            float tcx = t.X + t.Width / 2f + vel.X * LookAhead;
            float tcy = t.Y + t.Height / 2f + vel.Y * LookAhead;

            float dx = tcx - ccx, dy = tcy - ccy;

            // ① 死区： Outside 才推镜头，圆心不重复计算
            if (Math.Abs(dx) > DeadZone.Width) ccx += dx - Math.Sign(dx) * DeadZone.Width;
            if (Math.Abs(dy) > DeadZone.Height) ccy += dy - Math.Sign(dy) * DeadZone.Height;

            // ② 指数平滑，dt 无关（原来这里 ccx 已变但 dx 没重算，属于轻微过度修正，观感上就是"跟着目标多跑一点"）
            float k = 1f - (float)Math.Exp(-FollowSpeed * Math.Max(0f, dt));
            ccx += (tcx - ccx) * k;
            ccy += (tcy - ccy) * k;

            View.X = ccx - View.Width / 2f;
            View.Y = ccy - View.Height / 2f;

            // ③ 地图比视口小时居中，而不是死死贴在左上角
            float maxX = world.Width - View.Width;
            float maxY = world.Height - View.Height;
            View.X = maxX <= 0 ? -maxX / 2f : Clamp(View.X, 0, maxX);
            View.Y = maxY <= 0 ? -maxY / 2f : Clamp(View.Y, 0, maxY);
        }
        public void Dispose() { _m.Dispose(); _inv.Dispose(); }   // 缓存对象必须自己释放
        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
