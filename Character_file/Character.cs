using game_test.Item;
using game_test.Main;
using game_test.Map;
using game_test.Physics_2D;
using game_test.State_machine_floder;
using System.Numerics;
namespace game_test.Character_file
{
    public class Character
    {
        /// <summary>
        /// 【Physics2D 接入】角色对应的刚体。由 Main_play 在 PhysicsWorld2D 建好后赋值。
        /// 它是 Position / Velocity 的唯一来源：CharacterBody2.OnPostStep 每帧回写到下面两个旧属性。
        /// </summary>
        public CharacterBody2? PhysicsBody { get; set; }
        /// <summary>接地结论由刚体的脚下射线给出，状态机只读这个值。</summary>
        public bool Grounded => PhysicsBody?.Grounded ?? false;

        // internal：State_machine 本身是 internal，不能用 public 属性暴露（可访问性不一致）
        internal State_machine? state_machine;
        /// <summary>必须在 PhysicsBody 赋值之后调用，否则 State.Update 里拿不到刚体。</summary>
        public void StartStateMachine() => state_machine = new State_machine(this);
        public string Name { get; set; }
        public double Health { get; set; }
        public double Max_health => 100 + (Level * 20);
        public int Level { get; set; }
        public static float Collider_rectangle_width = 100f;
        public static float Collider_rectangle_height = 100f;
        /// <summary>检测碰撞的矩形区域（旧接口保留，物理已不走它）</summary>
        RectangleF Collider_check_rectangle
        {
            get
            {
                field.Location = new(Position.X + ((Width - Collider_rectangle_width) / 2), Position.Y - ((Collider_rectangle_height - Height) / 2));
                return field;
            }
        } = new(0, 0, Width + Collider_rectangle_width, Height + Collider_rectangle_height);
        /// <summary>角色坐标，采用世界坐标，左上角</summary>
        public Vector2 Position { get; set; } = new Vector2(100, 100);
        /// <summary>角色碰撞箱（旧接口保留；getter 每次读都会用当前 Position 刷新）</summary>
        public Collider Collider
        {
            get
            {
                return field.Collider_moved_rectangle(Position);
            }
        } = new Collider(new Vector2(0, 0), Width, Height);
        /// <summary>角色速度（由 CharacterBody2.OnPostStep 回写）</summary>
        public Vector2 Velocity { get; set; } = new Vector2(0, 0);

        public int Experience_to_get_up => 100 + (Level * 50);
        public int Experience_now
        {
            get;
            set
            {
                if (value < 0)
                {
                    field = 0;
                    return;
                }
                while (value >= Experience_to_get_up)
                {
                    int remaining = Experience_to_get_up;
                    Level++;
                    this.Health = Max_health;
                    value -= remaining;
                }
                field = value;
            }
        }
        public static int Height = 50;
        public static int Width = 50;
        public Bitmap body = new Bitmap(Height, Width);
        void Draw_character()
        {
            using (Graphics g = Graphics.FromImage(body))
            {
                g.Clear(Color.Blue);
            }
        }
        /// <summary>默认创建角色。状态机延后到 StartStateMachine() 再建。</summary>
        public Character()
        {
            this.Name = "mono";
            this.Level = 1;
            Health = Max_health;
            Draw_character();
        }
    }
}
