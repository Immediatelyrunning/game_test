using System.Numerics;
using game_test.input_manager;

namespace game_test.State_machine_floder
{
    internal class Move_state : State
    {
        public Move_state(State_machine state_Machine) : base(state_Machine, "Move_state")
        {
        }

        public override void Update(float Deltatime)
        {
            Move_character(Deltatime);
            base.Update(Deltatime); // 基类负责跳跃、重力、摩擦、积分、碰撞、边界、状态切换
        }

        public override void Change_state_to()
        {
            if (!Grounded)
                Change_state("In_air_state");
        }

        void Move_character(float Deltatime)
        {
            // 与基类同量纲：acceleration = 4 是「每帧 +4」，不能乘 Deltatime
            float step = Deltatime * 60f;

            float dir = 0f;
            if (Key_input.Is_key_donw(Keys.D)) dir += 1f;
            if (Key_input.Is_key_donw(Keys.A)) dir -= 1f;
            if (dir != 0f)
                Hero.Velocity += new Vector2(dir * Hero.acceleration * step, 0f);

            // 跳跃完全交给基类：统一读空格按下沿，且只有「脚下有支撑」才允许起跳
        }
    }
}