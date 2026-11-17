using game_test.Character_file;
using game_test.Item;
using game_test.Map;
using System.Numerics;
using static game_test.Item.Collider;
namespace game_test.State_machine_floder
{
    /// <summary>
    /// 基本状态
    /// </summary>
    class State
    {
        //public Platform collider_around => Hero.What_platform_around(platforms);//周围的平台
        public Character Hero => state_machine.Hero;
        public Collider collider_around => Hero.Nearest_collider;
        public bool Is_colliding => Hero.Is_colliding(Map.Get_where_block(Hero.Position));
        public bool Is_colliding_right//如果碰撞，同时角色右下角点在物品左上角，同时速度大于0则右边碰撞
        {
            get
            {
                return Is_colliding && Hero.Collider.Point_downright.X >= collider_around.Point_upleft.X && Hero.Velocity.X > 0;
            }
        }
        public bool Is_colliding_left
        {
            get
            {
                return Is_colliding && Hero.Collider.Point_upleft.X <= collider_around.Point_downright.X && Hero.Velocity.X < 0;
            }
        }
        /// <summary>
        /// 如果碰撞，同时角色左上角小于等于物品右下角点的Y坐标(向下为正)，同时角色速度向上则上面碰撞
        /// </summary>
        public bool Is_colliding_top
        {
            get
            {
                return Is_colliding && Hero.Collider.Point_upleft.Y <= collider_around.Point_downright.Y && Hero.Velocity.Y < 0;
            }
        }
        /// <summary>
        /// 判断角色可以上碰撞箱
        /// </summary>
        public bool Can_climb_up
        {
            get
            {
                return (collider_around.Point_upleft.Y - Hero.Collider.Point_downright.Y) < 2;
            }
        }
        /// <summary>
        /// 获得的地图
        /// </summary>
        public Map_creator_and_manager Map => Hero.form.map_creator_and_manager;
        /// <summary>
        /// 状态名
        /// </summary>
        public string Name { get; set; }
        State_machine state_machine { get; set; }
        public string Now_state => state_machine.current_state.Name;
        public State(State_machine state_Machine, string name)
        {
            state_machine = state_Machine;
            Name = name;
        }
        /// <summary>
        /// 这是状态机的更新方法，每个状态都会在每一帧调用这个方法，可以在这里实现状态的逻辑
        /// base.Update()包含了重力作用于角色，结算速度，帧结算，自动切换状态等逻辑，基本结算状态
        /// </summary>
        public virtual void Update()
        {
            Settling_basic_effects();
            Check_platform_collision();
            Out_of_map();
            Gravity_character();
        }
        void Out_of_map()//防止角色超出边界
        {
            if (Hero.Position.X < 0)
            {
                Hero.Position = new Vector2(0, Hero.Position.Y);
                Hero.Velocity = new Vector2(0, Hero.Velocity.Y);
            }
            if (Hero.Position.X >= Map.map_size.X - 15)
            {
                Hero.Position = new Vector2(Map.map_size.X - 15, Hero.Position.Y);
                Hero.Velocity = new Vector2(0, Hero.Velocity.Y);
            }
            if (Hero.Position.Y <= 15)
            {
                Hero.Position = new(Hero.Position.X, 15);
            }
        }
        void Check_platform_collision()
        {
            var hit = Hero.Collider.Resolve(collider_around);
            if (!hit.IsHit) return;
            // 1. 先把角色坐标推出碰撞箱
            Hero.Position = new Vector2(
                Hero.Position.X + hit.PushX,
                Hero.Position.Y + hit.PushY
            );
            // 2. 关键：同步推碰撞箱本身，不然下一帧 Collider_rectangle 还在老位置，会反复卡住
            Hero.Collider.Collider_moved_rectangle(Hero.Position);
            // 3. 按面修正速度
            switch (hit.Side)
            {
                case HitSide.Left:
                case HitSide.Right:
                    Hero.Velocity = new Vector2(0, Hero.Velocity.Y);
                    break;
                case HitSide.Bottom:
                    // 只有正在下落才算落地，防止从平台底部往上顶被吸住
                    if (Hero.Velocity.Y >= 0)
                        Hero.Velocity = new Vector2(Hero.Velocity.X, 0);
                    break;
                case HitSide.Top:
                    // 撞头，清零向上的速度
                    if (Hero.Velocity.Y < 0)
                        Hero.Velocity = new Vector2(Hero.Velocity.X, 0);
                    break;
            }
        }
        public void Gravity_character()//重力作用于角色
        {
            Vector2 velocity = new Vector2(0, 0);
            if (Hero.Position.Y < Hero.form.ClientSize.Height - Character.Height - 15)//只有角色未触底时才应用重力
            {
                velocity.Y += Hero.gravity;
                Hero.Velocity += velocity;
                Hero.Position += Hero.Velocity;
            }
            else//使角色触底时一直保持在地面上
            {
                Hero.Position = new Vector2(Hero.Position.X, Hero.form.ClientSize.Height - Character.Height - 15);
                Hero.Velocity = new Vector2(Hero.Velocity.X, 0);//落地时将垂直速度归零
            }
        }
        /// <summary>
        /// 结算速度，帧结算
        /// </summary>
        void Settling_basic_effects()
        {
            if (Now_state.Equals("In_air_state"))//在空中时
            {
                Hero.Velocity = new Vector2(Hero.Velocity.X * 0.95f, Hero.Velocity.Y); // 在空中时，水平速度*0.95，模拟空气阻力
                Hero.Position += Hero.Velocity;//应用摩擦力和重力
            }
            else
            {
                Hero.Position += Hero.Velocity;//先更新位置，再应用摩擦力和重力
                if (Is_colliding)
                {
                    Hero.Velocity = new Vector2(Hero.Velocity.X * collider_around.friction, Hero.Velocity.Y);
                    return;
                }
                Hero.Velocity = new Vector2(Hero.Velocity.X * Hero.friction, Hero.Velocity.Y); // 如果没有按下A或D键，则应用摩擦力减小水平速度
            }
        }
        /// <summary>
        /// 这是状态机的切换方法，可以在这里实现状态的切换逻辑
        /// </summary>
        /// <param name="new_state_name"></param>
        public virtual void Change_state(string new_state_name)
        {
            state_machine.Change_state(new_state_name);
        }
    }
    /// <summary>
    /// 角色状态机
    /// </summary>
    internal class State_machine
    {
        public Character Hero { get; set; }//状态机的主人公引用
        List<State> states = new List<State>();
        public State current_state { get; set; }
        System.Threading.Timer timer;
        /// <summary>
        /// 状态机，使用Timer来进行循环调用每一帧的Update方法，默认60帧每秒
        /// </summary>
        /// <param name="character"></param>
        public State_machine(Character character)
        {
            states.Add(new Basic_state(this));
            states.Add(new Move_state(this));
            states.Add(new In_air_state(this));
            //基础
            current_state = states[0];
            Hero = character;
            Play.Load_finished += (sender, e) =>
            {
                New_thread();
            };
        }
        void New_thread()
        {
            Thread thread = new Thread(() =>
            {
                //MessageBox.Show("状态机线程已启动");
                timer = new System.Threading.Timer((e) =>
                            {
                                current_state?.Update();
                            }, null, 0, 1000 / 60); // 60帧采样率
            });
            thread.IsBackground = true;
            thread.Name = "状态机";
            thread.Start();
        }
        public void Change_state(string Name)
        {
            foreach (var state in states)
            {
                if (state.Name == Name)
                {
                    current_state = state;
                    return;
                }
            }
            throw new Exception($"State '{Name}' not found in the state machine.");
        }
    }
}
