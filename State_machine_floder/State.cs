using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.input_manager;
using game_test.Physics_2D;

namespace game_test.State_machine_floder
{
    /// <summary>
    /// 状态基类（Physics2D 接入版）。
    ///
    /// 【改动】
    ///  · 不再继承 Base_class —— 原来 runner 会对 Basic/Move/In_air 三个实例【全部】
    ///    调 Update(dt)，加上 State_machine 的 Timer 又调一次 current，同一帧跑 4 遍物理。
    ///  · 重力 / 摩擦 / 积分 / 碰撞 / 边界 / 接地判定全部移交 PhysicsWorld2D + CharacterBody2。
    ///    这里只剩两件事：把按键写成「输入意图」、按 Grounded 切状态。
    ///  · 量纲换成 px/秒，旧的 acceleration / gravity / jump_force / Speed_scale 不再参与。
    /// </summary>
    class State
    {
        public Character Hero => state_machine.Hero;
        /// <summary>角色刚体；Main_play 在 World 建好后赋值，一定非空。</summary>
        protected CharacterBody2 Body => Hero.PhysicsBody!;
        /// <summary>接地区域由 CharacterBody2 的脚下射线在物理帧末刷新。</summary>
        public bool Grounded => Hero.Grounded;

        public string Name { get; set; }
        readonly State_machine state_machine;

        public State(State_machine state_Machine, string name)
        {
            state_machine = state_Machine;
            Name = name;
        }

        /// <summary>状态切换判定，由基类在帧末统一调用。</summary>
        public virtual void Change_state_to() { }

        /// <summary>
        /// Timer 每帧调一次（≈60Hz）。只读按键、只写意图缓冲，不碰 Position/Velocity。
        /// 按下沿状态放在 State_machine 上共享，切换状态时不会吞键、按住不会连跳。
        /// </summary>
        public virtual void Update(float Deltatime)
        {
            float dir = 0f;
            if (Key_input.Is_key_donw(Keys.A)) dir -= 1f;
            if (Key_input.Is_key_donw(Keys.D)) dir += 1f;
            Body.SetMoveIntent(dir);

            bool jumpDown = Key_input.Is_key_donw(Keys.Space);
            if (jumpDown && !state_machine.PrevJumpDown) Body.QueueJump();
            state_machine.PrevJumpDown = jumpDown;

            Change_state_to();
        }

        public virtual void Change_state(string new_state_name) => state_machine.Change_state(new_state_name);
    }

    /// <summary>角色状态机：唯一职责是驱动「输入意图 + 状态切换」。</summary>
    internal class State_machine:Base_class
    {
        public Character Hero { get; set; }
        /// <summary>跨状态共享的空格按下沿，避免切状态时重复触发跳跃。</summary>
        public bool PrevJumpDown;

        readonly List<State> states = new List<State>();
        public State current_state { get; set; }
        readonly object state_lock = new object();
        int updating = 0;
        System.Threading.Timer timer;   // 持有引用，防止被 GC 回收

        public State_machine(Character character)
        {
            states.Add(new Basic_state(this));
            states.Add(new Move_state(this));
            states.Add(new In_air_state(this));
            current_state = states[0];
            Hero = character;
            //Start_update_loop();
        }
        public override void Update(float Deltatime)
        {
            base.Update(Deltatime);
            lock (state_lock) current_state?.Update(Deltatime);
        }
        /// <summary>用真实经过时间算 dt，并防止 Timer 回调重入。</summary>
        void Start_update_loop()
        {
            var sw = Stopwatch.StartNew();
            double last = sw.Elapsed.TotalSeconds;
            timer = new System.Threading.Timer(_ =>
            {
                if (Interlocked.Exchange(ref updating, 1) != 0) return;
                try
                {
                    double now = sw.Elapsed.TotalSeconds;
                    float dt = (float)(now - last);
                    last = now;
                    if (dt <= 0f) return;
                    if (dt > 0.05f) dt = 0.05f;

                    State s;
                    lock (state_lock) s = current_state;
                    s?.Update(dt);
                }
                finally
                {
                    Interlocked.Exchange(ref updating, 0);
                }
            }, null, 0, 1000 / 60);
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
