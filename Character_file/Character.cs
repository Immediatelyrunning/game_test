using game_test.Item;
using game_test.Main;
using game_test.Map;
using game_test.State_machine_floder;
using System.Numerics;
namespace game_test.Character_file
{
    public class Character
    {
        internal readonly State_machine state_machine;//角色的状态机
        /// <summary>
        /// 摩擦乘数每帧结算到速度上，值越小摩擦力越大，范围0-1
        /// </summary>
        public float friction_air = 0.95f;
        public float friction = 0.75f;
        public float Max_speed { get; } = 20;//角色最大移动速度
        public float jump_force = -15f;
        public float acceleration = 4f; // 加速度，值越大角色加速越快
        public float gravity = 1f;//重力加速度
        /// <summary>
        /// 主控类
        /// </summary>
        public Main_play Main_play { get; set; }
        /// <summary>
        /// 角色所在窗口
        /// </summary>
        public Form Form=>Main_play._view;
        public string Name { get; set; }
        public double Health { get; set; }
        public double Max_health => 100 + (Level * 20);//角色最大生命值
        public int Level { get; set; }
        public static float Collider_rectangle_width = 100f;
        public static float Collider_rectangle_height = 100f;
        /// <summary>
        /// 检测碰撞的矩形区域
        /// </summary>
        RectangleF Collider_check_rectangle
        {
            get
            {
                field.Location = new(Position.X + ((Width - Collider_rectangle_width) / 2), Position.Y - ((Collider_rectangle_height - Height) / 2));
                return field;
            }
        } = new(0, 0, Width + Collider_rectangle_width, Height + Collider_rectangle_height);
        /// <summary>
        /// 角色坐标，采用世界坐标
        /// </summary>
        public Vector2 Position { get; set; } = new Vector2(100, 100);//角色位置
        /// <summary>
        /// 角色碰撞箱
        /// </summary>
        public Collider Collider
        {
            get
            {
                return field.Collider_moved_rectangle(Position);
            }
        } = new Collider(new Vector2(0, 0), Width, Height);
        /// <summary>
        /// 这是角色的速度，X轴为水平速度，Y轴为垂直速度
        /// </summary>
        public Vector2 Velocity { get; set; } = new Vector2(0, 0);//角色速度

        public int Experience_to_get_up => 100 + (Level * 50);//角色升级所需经验值
        public bool Is_character_on_ground()
        {
            return Position.Y >= Form.ClientSize.Height - Height - 15;//角色是否在地面上
        }
        public int Experience_now
        {
            get;
            set
            {
                // 1. 防御性编程：如果传入负数，直接设为 0（或者根据你的游戏规则处理）
                if (value < 0)
                {
                    field = 0;
                    return;
                }
                // 3. 使用 while 循环处理“连升多级”的情况（比如一次加 1000 经验）
                while (value >= Experience_to_get_up)
                {
                    //在没升级时记录最大经验，以防出现升级后当前经验值为负数
                    int remaining = Experience_to_get_up;
                    Level++;
                    this.Health = Max_health; // 升级时恢复生命值
                    value -= remaining;
                }
                // 4. 最后将剩余经验存入后备字段（这里必须用 field，不能用 Experience_now）
                field = value;
            }
        }
        public static int Height = 50;//角色的高度
        public static int Width = 50;//角色的宽度
        public Bitmap body = new Bitmap(Height, Width);//角色的绘图对象
        void Draw_character()//绘制角色的图像,初始化角色图像
        {
            using (Graphics g = Graphics.FromImage(body))
            {
                g.Clear(Color.Blue);
            }
        }
        /// <summary>
        /// 默认创建角色
        /// </summary>
        public Character(Main_play main)
        {
            Main_play = main;
            this.Name = "mono";
            this.Level = 1;
            Health = Max_health;
            Draw_character();
            state_machine = new State_machine(this);
        }
        /// <summary>
        /// 角色最近的碰撞箱
        /// </summary>
        public Collider Nearest_collider;
        /// <summary>
        /// 检测区块内的碰撞箱是否与角色重叠
        /// </summary>
        /// <param name="block">角色所在区块</param>
        /// <returns></returns>
        public bool Is_colliding(Block block)
        {
            foreach (var item in block.blocks)
            {
                if (this.Collider.Is_colliding(item.Value.Collider))
                {
                    Nearest_collider = item.Value.Collider;
                    return true;
                }
            }
            return false;
        }
        public void Show_character_info()
        {
            Show_character show_Character = new Show_character(this);
            show_Character.Show();
        }
    }
}
