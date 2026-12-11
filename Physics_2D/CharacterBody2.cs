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
    /// 角色 ⇄ 刚体适配层。放在 Physics_2D 命名空间里，Character.cs 已有的
    /// using game_test.Physics_2D; 直接生效，不用加新 using。
    ///
    /// 【线程模型】runner 把 PhysicsWorld2D 和 State_machine 的 Timer 放在不同线程：
    ///   Timer 线程      → SetMoveIntent / QueueJump（只写 volatile/Interlocked 字段）
    ///   物理 worker     → BeforeStep 里 ConsumeIntent 真正改 Velocity
    ///                  → OnPostStep 里回写 Character.Position / Velocity
    /// 这样 Character.Position 只有一个写者，相机在 AfterStep 里读，不会撕裂。
    ///
    /// 【手感】土狼时间、跳跃缓冲、脚下射线探针都搬到这里，State.cs 只剩「读按键 + 切状态」。
    /// </summary>
    public sealed class CharacterBody2 : DynamicBody2
    {
        readonly Character _hero;

        // ---- 调参（px / 秒；与 State.cs 旧的「像素/帧」不是一套量纲）----
        public float GroundSpeed = 600f;
        public float AirSpeed = 600f;        // 空中操控略弱
        public float JumpSpeed = 430f;       // 起跳冲量对应的速度
        public float CoyoteTime = 0.12f;
        public float JumpBufferTime = 0.12f;
        public float GroundProbe = 5f;

        // ---- 输入意图：Timer 线程写，物理 worker 读 ----
        int _dir;                 // -1 / 0 / 1
        int _jumpQueued;          // 0 / 1
        float _coyote, _buffer;
        public bool Grounded { get; private set; }

        /// <summary>旧 Position 是【左上角】，刚体 Position 是【质心】，构造时加半宽高。</summary>
        public CharacterBody2(Character hero, Material2? mat = null)
            : base(new Vector2(hero.Position.X + Character.Width / 2f,
                               hero.Position.Y + Character.Height / 2f))
        {
            _hero = hero;
            Tag = hero;
            FixedRotation = true;            // 平台角色不翻滚
            AddRectangle(RectangleFShape.Centered(Character.Width, Character.Height),
                         mat ?? new Material2(1f, 0.2f, 0.2f));
            RebuildMass();                  // 设完 FixedRotation 必须重算 invInertia
            //LinearDamping = 0f;             // 水平速度完全由意图决定
            AngularDamping = 0f;
            GravityScale = 1f;
            AllowSleep = false;             // 角色常驻唤醒
            Grounded = false;
        }

        // ---- Timer 线程调用：只做原子写，不碰物理状态 ----
        public void SetMoveIntent(float dir) => Volatile.Write(ref _dir, Math.Sign(dir));
        public void QueueJump() => Interlocked.Exchange(ref _jumpQueued, 1);

        /// <summary>
        /// 物理 worker 在 PhysicsWorld2D.BeforeStep 里调用：把缓冲的意图变成速度/冲量。
        /// 跳跃缓冲 + 土狼时间在这里统一处理，状态切换不会吞键、按住不会连跳。
        /// </summary>
        public void ConsumeIntent()
        {
            int d = Volatile.Read(ref _dir);
            bool wantJump = Interlocked.Exchange(ref _jumpQueued, 0) == 1;
            if (wantJump) _buffer = JumpBufferTime;

            float speed = Grounded ? GroundSpeed : AirSpeed;
            SetVelocity(new Vector2(d * speed, Velocity.Y));

            if (_buffer > 0f && (Grounded || _coyote > 0f))
            {
                _buffer = 0f; _coyote = 0f;
                Jump(JumpSpeed);
                Grounded = false;
            }
        }

        /// <summary>用冲量起跳，而不是直接设速度：接触求解器才能正确约束。</summary>
        public void Jump(float speed) => ApplyImpulse(new Vector2(0f, -Mass * speed), Vector2.Zero);

        /// <summary>
        /// 脚下支撑探测：查脚底 ±probe 一小条里有没有「顶面贴着脚底」的刚体。
        ///
        /// 不用 RayCast：角色站立时允许 0.5px 穿透（PenetrationSlop），
        /// 射线起点可能落在平台内部，从内部出发的射线会被判定为「没进入」而漏检。
        /// 用宽相 Aabb 查询最稳，且站在掉落箱子上也能起跳。
        /// 替代原来 Character.Is_character_on_ground()——它比的是窗口高度，本来就是错的。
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
        /// 每个固定子步末尾由 World 调用：刷新接地、递减计时器、回写旧数据模型。
        /// 这是 Character.Position / Velocity 的【唯一写者】。
        /// </summary>
        public override void OnPostStep(float dt)
        {
            var w = World;
            bool g = w != null && IsOnGround(w, GroundProbe) && Velocity.Y >= -1f;
            _coyote = g ? CoyoteTime : MathF.Max(0f, _coyote - dt);
            _buffer = MathF.Max(0f, _buffer - dt);
            Grounded = g;

            _hero.Position = new Vector2(Position.X - Character.Width / 2f,
                                         Position.Y - Character.Height / 2f);
            _hero.Velocity = Velocity;
            // Collider 的 getter 本身会用 Position 刷新矩形；这里显式再同步一次，
            // 保证旧代码（Is_colliding / 调试面板）随时读到的是当前帧数据。
            _hero.Collider.Collider_moved_rectangle(_hero.Position);
        }
    }
}
