#nullable enable
using System;
using System.Drawing;
using System.Numerics;
using System.Threading;
using game_test.Character_file;
using game_test.Physics_2D;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 角色 ⇄ 刚体适配层（Move() / velocity / 加速度版）。
    ///
    /// 【脚本驱动角色的两条数据通道】
    ///   ScriptVelocity  —— 只读反馈：物理帧末把【真实速度】发布到这里（含 Y、含撞墙修正），
    ///                      状态级每帧从它开始积分，这就是「上一帧的 velocity」，不会再是 0。
    ///   Move(Vector2)   —— 提交入口：状态级把「按加速度设计好的 velocity」传进来，
    ///                      引擎只取 X，Y 由重力 / 跳跃冲量 / 碰撞求解器全权负责。
    ///
    /// 【为什么 Velocity 不直接给状态级写】
    ///   基类 Body2.Velocity 是刚体真实状态，由物理 worker 独占写；
    ///   State_machine 与 PhysicsWorld2D 都在 runner 的 snapshot 里，可能分到不同 worker 并行。
    ///   直接跨线程写会撕裂、会被 BeforeStep 覆盖、会把重力 Y 一起抹掉。
    ///   所以拆成「只读反馈 + 只提交 X」，各通道单一写者，全部 Interlocked，零分配。
    ///
    /// 语义对应 Unity：CharacterController 的 velocity + Move()，但传的是【速度】而非位移，
    /// 因为位移由物理侧固定步统一积分，避免状态机可变 dt 与物理固定 dt 各乘一遍。
    /// </summary>
    public sealed class CharacterBody2 : DynamicBody2
    {
        readonly Character _hero;

        // ---- 垂直方向 / 跳跃手感（归物理侧）----
        public float JumpSpeed = 430f;
        public float CoyoteTime = 0.12f;
        public float JumpBufferTime = 0.12f;
        public float GroundProbe = 5f;

        // ---- 兼容字段：已废弃，不再驱动任何计算 ----
        // 30 px/帧 ≈ 1800 px/s²；旧的「每帧加固定值」写法请换成 State 里的 Acceleration * dt。
        public float Ground_speed_add = 30f;
        public float GroundSpeed = 260f;
        public float AirSpeed = 190f;

        // ---- 通道 A：物理侧反馈（OnPostStep 独占写，状态级只读）----
        long _feedbackVX, _feedbackVY;
        /// <summary>
        /// 状态级眼里的 velocity：上一帧物理结算完的【真实速度】。
        /// 这是惯性积分的基准，撞墙被弹回、被箱子推走后自动接续。
        /// 只读；要改请算出新的 Vector2 再传给 Move()。
        /// </summary>
        public Vector2 ScriptVelocity => new Vector2(
            Interlocked.Read(ref _feedbackVX) / 1000f,
            Interlocked.Read(ref _feedbackVY) / 1000f);

        // ---- 通道 B：状态级提交的设计速度（状态机写，物理 worker 读）----
        long _intentVX;
        int _dir;
        int _jumpQueued;
        /// <summary>调试 / HUD 用：状态级最近提交的方向。</summary>
        public int IntentDir => Volatile.Read(ref _dir);
        /// <summary>兼容上一版的便捷属性。</summary>
        public float ActualVX => ScriptVelocity.X;

        float _coyote, _buffer;
        int _grounded;
        public bool Grounded
        {
            get => Volatile.Read(ref _grounded) == 1;
            private set => Volatile.Write(ref _grounded, value ? 1 : 0);
        }

        /// <summary>旧 Position 是【左上角】，刚体 Position 是【质心】，构造时加半宽高。</summary>
        public CharacterBody2(Character hero, Material2? mat = null)
            : base(new Vector2(hero.Position.X + Character.Width / 2f,
                               hero.Position.Y + Character.Height / 2f))
        {
            _hero = hero;
            Tag = hero;
            FixedRotation = true;            // 平台角色不翻滚
            // ★ friction 必须为 0：否则 Coulomb 摩擦冲量每迭代把水平速度往 0 拉，
            //   会直接吃掉状态级按加速度积出来的惯性。
            AddRectangle(RectangleFShape.Centered(Character.Width, Character.Height),
                         mat ?? new Material2(1f, 0f, 0f));
            RebuildMass();
            LinearDamping = 0f;             // 水平速度完全由状态级设计，引擎不偷偷减速
            AngularDamping = 0f;
            GravityScale = 1f;
            AllowSleep = false;
            Grounded = false;

            // 初值同步一次，避免第一帧 ScriptVelocity 读到 0 之外再无参照
            Interlocked.Exchange(ref _feedbackVX, (long)MathF.Round(hero.Velocity.X * 1000f));
            Interlocked.Exchange(ref _feedbackVY, (long)MathF.Round(hero.Velocity.Y * 1000f));
        }

        /// <summary>
        /// ★ Move() 入口：状态级把按加速度设计好的 velocity 传进来。
        /// 【只取 X】—— designedVelocity.Y 会被忽略，Y 永远归物理侧，脚本绝不覆盖。
        /// 这一调用只写意图缓冲，不碰刚体 Velocity，跨线程安全。
        /// </summary>
        public void Move(Vector2 designedVelocity)
        {
            Interlocked.Exchange(ref _intentVX, (long)MathF.Round(designedVelocity.X * 1000f));
            Volatile.Write(ref _dir, Math.Sign(designedVelocity.X));
        }

        /// <summary>兼容旧调用：只给方向时沿用上一次提交的速度。</summary>
        public void SetMoveIntent(float dir) => Volatile.Write(ref _dir, Math.Sign(dir));
        public void SetMoveIntent(float dir, float vx) => Move(new Vector2(vx, 0f));
        public void QueueJump() => Interlocked.Exchange(ref _jumpQueued, 1);

        /// <summary>
        /// 物理 worker 在 PhysicsWorld2D.BeforeStep 里调用。
        /// ★ 只覆盖 X，Y 原样保留 —— 重力、跳跃冲量、接触分离照常作用。
        /// </summary>
        public void ConsumeIntent()
        {
            float vx = Interlocked.Read(ref _intentVX) / 1000f;
            Velocity = new Vector2(vx, Velocity.Y);

            bool wantJump = Interlocked.Exchange(ref _jumpQueued, 0) == 1;
            if (wantJump) _buffer = JumpBufferTime;
            if (_buffer > 0f && (Grounded || _coyote > 0f))
            {
                _buffer = 0f; _coyote = 0f;
                Jump(JumpSpeed);
                Grounded = false;
            }
        }

        public void Jump(float speed) => ApplyImpulse(new Vector2(0f, -Mass * speed), Vector2.Zero);

        /// <summary>
        /// 脚下支撑：查脚底 ±probe 一小条里有没有「顶面贴着脚底」的刚体。
        /// 不用 RayCast —— 站立时允许 0.5px 穿透，射线起点可能落在平台内部而漏检。
        /// </summary>
        public bool IsOnGround(Physics_world_2D world, float probe = 5f)
        {
            float halfW = Character.Width / 2f;
            float feet = Position.Y + Character.Height / 2f;
            var area = new Aabb2(
                new Vector2(Position.X - halfW + 3f, feet - probe),
                new Vector2(Position.X + halfW - 3f, feet + probe));

            foreach (var b in world.QueryAabb(area))
            {
                if (ReferenceEquals(b, this)) continue;
                float top = b.Rect.Y;
                if (top >= feet - probe && top <= feet + probe) return true;
            }
            return false;
        }

        /// <summary>
        /// 每个固定子步末尾由 World 调用：刷新接地、回写旧数据模型，
        /// 并把【真实速度 Vector2】发布给状态级，形成惯性闭环。
        /// 这是 Character.Position / Velocity 的唯一写者。
        /// </summary>
        public override void OnPostStep(float dt)
        {
            var w = World;
            bool g = w != null && IsOnGround(w, GroundProbe) && Velocity.Y >= -1f;
            _coyote = g ? CoyoteTime : MathF.Max(0f, _coyote - dt);
            _buffer = MathF.Max(0f, _buffer - dt);
            Grounded = g;

            Interlocked.Exchange(ref _feedbackVX, (long)MathF.Round(Velocity.X * 1000f));
            Interlocked.Exchange(ref _feedbackVY, (long)MathF.Round(Velocity.Y * 1000f));

            _hero.Position = new Vector2(Position.X - Character.Width / 2f,
                                         Position.Y - Character.Height / 2f);
            _hero.Velocity = Velocity;
            _hero.Collider.Collider_moved_rectangle(_hero.Position);
        }
    }
}
