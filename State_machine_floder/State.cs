using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows.Forms;
using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.input_manager;
using game_test.Physics_2D;

namespace game_test.State_machine_floder
{
    /// <summary>
    /// 状态基类（Move() / velocity / 加速度版）。
    ///
    /// 【这一版长什么样】状态级自己持有一份 velocity，按加速度积分，然后调 Move() 提交：
    ///
    ///   Vector2 v = Velocity;                       // = Body.ScriptVelocity，上一帧物理真实值
    ///   v.X = dir != 0 ? v.X + dir * Acceleration * dt
    ///                  : Approach(v.X, 0, Deceleration * dt);
    ///   v.X = Clamp(v.X, -MaxSpeed, MaxSpeed);
    ///   Body.Move(v);                               // ★ Move() 入口，只提交 X
    ///
    /// 【三条铁律】
    ///  ① 加速度方式：v += a * dt，帧率无关；松键用线性减速度逼近 0（滑行）。
    ///  ② 只设计 X。v.Y 是物理侧结算出来的重力/跳跃/碰撞结果，只作参考，
    ///     绝不写回刚体 —— Move() 内部会忽略 Y。
    ///  ③ 状态级不写 Body.Velocity。State_machine 与 PhysicsWorld2D 都在 runner 的
    ///     snapshot 里，可能分到不同 worker 并行；Move() 写的是线程安全的意图缓冲。
    ///
    /// 【为什么这就是「上一帧速度」】
    ///   Velocity 来自 CharacterBody2.ScriptVelocity，由 OnPostStep 在物理帧末发布，
    ///   存的是刚体真实速度（含撞墙修正）。它跨状态共享，Move → In_air → Move 不清零，
    ///   所以惯性不会断，也永远不会读到恒为 0 的本地缓存。
    /// </summary>
    class State
    {
        public Character Hero => state_machine.Hero;
        protected CharacterBody2 Body => Hero.PhysicsBody!;
        /// <summary>接地结论由 CharacterBody2 在物理帧末刷新（volatile，跨线程可见）。</summary>
        public bool Grounded => Hero.Grounded;

        /// <summary>
        /// ★ 状态级持有的 velocity。只读反馈值：上一个物理步结算完的【真实速度】。
        /// Vector2 是值类型，要改请用局部变量接住（见 Move()）。
        /// </summary>
        protected Vector2 Velocity => Body.ScriptVelocity;

        public string Name { get; set; }
        protected readonly State_machine state_machine;

        // ---- 加速度三要素（子状态覆写这里改手感）----
        /// <summary>按住方向键的水平加速度 px/s²。越大起步越冲。</summary>
        protected virtual float Acceleration => 1800f;
        /// <summary>松键后的线性减速度 px/s²。越小滑得越远。</summary>
        protected virtual float Deceleration => 2400f;
        /// <summary>水平速度上限 px/s。</summary>
        protected virtual float MaxSpeed => 260f;

        public State(State_machine state_Machine, string name)
        {
            state_machine = state_Machine;
            Name = name;
        }

        /// <summary>状态切换判定，由基类在帧末统一调用。</summary>
        public virtual void Change_state_to() { }

        /// <summary>
        /// ★ Move()：状态级唯一的移动步骤。按加速度积分水平速度，然后提交给物理侧。
        /// 这里不做位移、不碰 Y、不写刚体 Velocity —— 位移由物理固定步统一积分，
        /// 避免状态机可变 dt 与物理 1/60 固定 dt 各乘一遍（上一轮 AddForce 分析里的双重时间基准）。
        /// </summary>
        protected void Move(float dt)
        {
            float dir = (Key_input.Is_key_donw(Keys.D) ? 1f : 0f)
                      - (Key_input.Is_key_donw(Keys.A) ? 1f : 0f);

            Vector2 v = Velocity;      // ← 上一帧真实速度，惯性基准

            if (dir != 0f)
                v.X = Clamp(v.X + dir * Acceleration * dt, -MaxSpeed, MaxSpeed);
            else
                v.X = Approach(v.X, 0f, Deceleration * dt);

            state_machine.MoveVX = v.X;   // HUD / 调试快照（跨状态共享）
            Body.Move(v);                 // ★ 提交：引擎只取 v.X，v.Y 被忽略
        }

        /// <summary>runner 每帧调一次（dt ≈ 1/60）。只读按键、算 velocity、调 Move()。</summary>
        public virtual void Update(float Deltatime)
        {
            float dt = Deltatime;
            if (dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;      // 切后台回来别一帧冲出去

            Move(dt);                         // ← 移动全在这里

            bool jumpDown = Key_input.Is_key_donw(Keys.Space);
            if (jumpDown && !state_machine.PrevJumpDown) Body.QueueJump();
            state_machine.PrevJumpDown = jumpDown;

            Change_state_to();
        }

        protected static float Clamp(float v, float lo, float hi) =>
            v < lo ? lo : v > hi ? hi : v;

        /// <summary>线性逼近目标值，用于刹车（不会过冲反向）。</summary>
        protected static float Approach(float v, float target, float maxDelta)
        {
            if (v < target) return MathF.Min(v + maxDelta, target);
            if (v > target) return MathF.Max(v - maxDelta, target);
            return target;
        }

        public virtual void Change_state(string new_state_name) => state_machine.Change_state(new_state_name);
    }

    /// <summary>
    /// 角色状态机：由 runner 驱动（继承 Base_class），不再自己起 Timer。
    /// 唯一职责：驱动「Move() + 状态切换」。
    /// </summary>
    internal class State_machine : Base_class
    {
        public Character Hero { get; set; }
        /// <summary>跨状态共享的空格按下沿，避免切状态时重复触发跳跃。</summary>
        public bool PrevJumpDown;
        /// <summary>本帧 Move() 算出的目标水平速度快照（px/s），HUD / 调试用。</summary>
        public float MoveVX;

        readonly List<State> states = new List<State>();
        public State current_state { get; set; }
        readonly object state_lock = new object();

        public State_machine(Character character)
        {
            states.Add(new Basic_state(this));
            states.Add(new Move_state(this));
            states.Add(new In_air_state(this));
            current_state = states[0];
            Hero = character;
        }

        public override void Update(float Deltatime)
        {
            lock (state_lock) current_state?.Update(Deltatime);
        }

        public void Change_state(string Name)
        {
            lock (state_lock)
            {
                foreach (var state in states)
                    if (state.Name == Name) { current_state = state; return; }
            }
            throw new Exception($"State '{Name}' not found in the state machine.");
        }
    }
}
