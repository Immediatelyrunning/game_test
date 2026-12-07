using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.Item;
using game_test.Map;
using game_test.input_manager;

namespace game_test.State_machine_floder
{
    /// <summary>
    /// 所有状态的基类：统一的物理结算流水线。
    ///
    /// 【量纲】Velocity = 像素/帧（60Hz）。Character 里的 acceleration / gravity /
    /// jump_force / Max_speed 全都是「每帧」数值，不是「每秒」。
    /// 统一用 step = Deltatime * 60 把真实耗时折算成帧数（60Hz 下 step = 1），
    /// 加速度、重力、摩擦、位移全部乘同一个 step，量纲才自洽。
    /// 上一版只把位移改成 * step，加速度和重力却仍乘 Deltatime，
    /// 于是速度被削到 1/60（走不动）、重力也只有 1/60（跳起来几乎不落地）。
    ///
    /// 【接地】只认「脚下支撑」和「地图底边」，不再用任意 AABB 重叠，
    /// 也不再调用 Character.Is_character_on_ground()（它比的是窗口高度，不是世界地图高度）。
    /// </summary>
    class State : Base_class
    {
        // ===== 调参入口 =====
        /// <summary>整体位移倍率。还嫌慢调到 1.5 ~ 2；只作用于位移，不改加速度数值。</summary>
        protected const float Speed_scale = 2.5f;
        /// <summary>土狼时间（秒）。默认 0 = 离地立刻不能跳，避免「没踩到东西还能跳」。</summary>
        protected const float Coyote_time = 0f;
        /// <summary>跳跃缓冲（秒）：落地前提前按下的空格会被记住。</summary>
        protected const float Jump_buffer_time = 0.10f;
        /// <summary>脚下探针容差（像素）。调大容易把侧面墙也当成地面。</summary>
        const float Foot_probe = 4f;

        public Character Hero => state_machine.Hero;
        public Collider collider_around => Hero.Nearest_collider;
        public Map_creator_and_manager Map => Hero.Main_play.map_creator_and_manager;

        public string Name { get; set; }
        State_machine state_machine { get; set; }
        public string Now_state => state_machine.current_state.Name;

        // 接地状态：只由「脚下支撑」或「地图底边」置位，绝不由任意 AABB 重叠置位
        bool grounded_this_frame = false;
        float coyote_timer = 0f;
        float jump_buffer = 0f;
        bool prev_jump_down = false;
        Collider ground_collider = null;   // 上一帧脚下踩着的方块，用于取平台摩擦

        /// <summary>是否处于地面状态（帧末反映本帧结算结果）</summary>
        public bool Grounded => grounded_this_frame || coyote_timer > 0f;
        public State(State_machine state_Machine, string name)
        {
            state_machine = state_Machine;
            Name = name;
        }

        /// <summary>状态切换判定，由基类在帧末统一调用。</summary>
        public virtual void Change_state_to() { }

        public override void Update(float Deltatime)
        {
            if (Deltatime <= 0f) return;
            float step = Deltatime*Speed_scale;   // 归一化帧步长，60Hz 下 ≈ 1
            bool in_air = Now_state.Equals("In_air_state");
            // --- 帧初：用「上一帧的脚下支撑结论」决定本帧能否起跳 ---
            bool was_grounded = grounded_this_frame;
            coyote_timer = was_grounded ? Coyote_time : Math.Max(0f, coyote_timer - Deltatime);
            grounded_this_frame = false;      // 由本帧碰撞结算重新填充
            jump_buffer = Math.Max(0f, jump_buffer - Deltatime);
            // 跳跃输入在基类统一读按下沿，状态切换不会吞键；按住不会连跳
            bool jump_down = Key_input.Is_key_donw(Keys.Space);
            if (jump_down && !prev_jump_down) jump_buffer = Jump_buffer_time;
            prev_jump_down = jump_down;

            Gravity_character(step);

            // 只有「上一帧确实脚下有支撑」才允许跳。
            // 不再看 Is_colliding（任意方向重叠，撞墙/顶头都算），
            // 也不再调用 Is_character_on_ground()（比的是 Form.ClientSize.Height）。
            if ((was_grounded || coyote_timer > 0f) && jump_buffer > 0f)
            {
                jump_buffer = 0f;
                coyote_timer = 0f;
                ground_collider = null;
                // Y 向下为正，统一取负向上；jump_force 本身是 -15，这里不依赖它的符号
                Hero.Velocity = new Vector2(Hero.Velocity.X, -Math.Abs(Hero.jump_force));
                in_air = true;
            }

            Apply_friction(step, in_air);
            Clamp_horizontal_speed();

            // 唯一一次位置积分
            Hero.Position += Hero.Velocity * step * Speed_scale;

            // 积分后再同步碰撞箱、再做检测：用新位置，不会漏掉快速下落穿平台
            Hero.Collider.Collider_moved_rectangle(Hero.Position);
            Block block = Map.Block_now;
            Hero.Nearest_collider = null;                        // 清掉上一帧的脏数据
            bool colliding = block != null && Hero.Is_colliding(block);
            Collider support = Find_support(block);

            Resolve_collisions(support, colliding);
            Out_of_map();

            Change_state_to();
        }

        /// <summary>
        /// 脚下支撑探测：只看角色底边下方一小条内有没有方块顶面。
        /// 侧面贴墙、头顶撞天花板、悬空都不会返回支撑 —— 这些情况一律不能跳。
        /// 上升期（Velocity.Y &lt; 0）直接返回 null，起跳不会被吸回平台。
        /// 不依赖 Collider.Resolve 的最小穿透启发式：角色水平浅重叠时它会把落地误判成侧面。
        /// </summary>
        Collider Find_support(Block block)
        {
            if (block == null || Hero.Velocity.Y < 0f) return null;
            float feet = Hero.Position.Y + Character.Height;
            float left = Hero.Position.X + 3f;
            float right = Hero.Position.X + Character.Width - 3f;
            foreach (var item in block.blocks)
            {
                var c = item.Value.Collider;
                if (c == null) continue;
                if (c.Right <= left || c.Left >= right) continue;              // 水平没踩着
                if (c.Top >= feet - Foot_probe && c.Top <= feet + Foot_probe) // 顶面贴着脚底
                    return c;
            }
            return null;
        }

        void Resolve_collisions(Collider support, bool colliding)
        {
            // 1) 落地：垂直钳位到支撑面，只认脚下
            if (support != null && Hero.Velocity.Y >= 0f)
            {
                Hero.Position = new Vector2(Hero.Position.X, support.Top - Character.Height);
                Hero.Velocity = new Vector2(Hero.Velocity.X, 0f);
                Hero.Collider.Collider_moved_rectangle(Hero.Position);
                grounded_this_frame = true;
                ground_collider = support;
            }
            else if (Hero.Velocity.Y >= 0f)
            {
                ground_collider = null;
            }

            // 2) 侧面 / 头顶分离。Bottom 一律忽略：落地已在上面钳位，
            //    上升时若仍和脚下平台有重叠也不能被推回去（否则跳不起来）。
            if (!colliding) return;
            Collider near = Hero.Nearest_collider;
            if (near == null) return;
            var hit = Hero.Collider.Resolve(near);
            if (!hit.IsHit || hit.Side == Collider.HitSide.Bottom) return;

            Hero.Position = new Vector2(Hero.Position.X + hit.PushX, Hero.Position.Y + hit.PushY);
            Hero.Collider.Collider_moved_rectangle(Hero.Position);
            switch (hit.Side)
            {
                case Collider.HitSide.Left:
                case Collider.HitSide.Right:
                    Hero.Velocity = new Vector2(0f, Hero.Velocity.Y);
                    break;
                case Collider.HitSide.Top:
                    if (Hero.Velocity.Y < 0f)
                        Hero.Velocity = new Vector2(Hero.Velocity.X, 0f);
                    break;
            }
        }
        /// <summary>重力只改速度，且同样按「每帧」结算（step 而不是 Deltatime）。</summary>
        public void Gravity_character(float step)
        {
            Hero.Velocity += new Vector2(0f, Hero.gravity * step);
        }
        void Apply_friction(float step, bool in_air)
        {
            float k = in_air ? Hero.friction_air
                             : (ground_collider != null ? ground_collider.friction : Hero.friction);
            if (k < 0f) k = 0f;
            else if (k > 1f) k = 1f;
            Hero.Velocity = new Vector2(Hero.Velocity.X * (float)Math.Pow(k, step), Hero.Velocity.Y);
        }

        void Clamp_horizontal_speed()
        {
            if (Hero.Max_speed <= 0f) return;
            float vx = Hero.Velocity.X;
            if (Math.Abs(vx) > Hero.Max_speed)
                Hero.Velocity = new Vector2(vx > 0f ? Hero.Max_speed : -Hero.Max_speed, Hero.Velocity.Y);
        }
        void Out_of_map()
        {
            float x = Hero.Position.X;
            float y = Hero.Position.Y;
            float vx = Hero.Velocity.X;
            float vy = Hero.Velocity.Y;

            if (x < 0f) { x = 0f; vx = 0f; }
            if (x >= Map.map_size.X - 15f) { x = Map.map_size.X - 15f; vx = 0f; }
            if (y <= 15f) { y = 15f; if (vy < 0f) vy = 0f; }

            // 地图底边也算地面，用 map_size（世界坐标），不用 Form.ClientSize
            float floor = Map.map_size.Y - Character.Height - 15f;
            if (y >= floor)
            {
                y = floor;
                if (vy > 0f) vy = 0f;
                if (Hero.Velocity.Y >= 0f) { grounded_this_frame = true; ground_collider = null; }
            }
            Hero.Position = new Vector2(x, y);
            Hero.Velocity = new Vector2(vx, vy);
            Hero.Collider.Collider_moved_rectangle(Hero.Position);
        }
        public virtual void Change_state(string new_state_name)
        {
            state_machine.Change_state(new_state_name);
        }
    }

    /// <summary>角色状态机</summary>
    internal class State_machine
    {
        public Character Hero { get; set; }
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
            Start_update_loop();
        }

        /// <summary>用真实经过时间算 dt，并防止 Timer 回调重入造成同一帧结算两次。</summary>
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
                    if (dt > 0.05f) dt = 0.05f; // 卡顿/切后台回来时钳制，避免一帧穿墙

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
