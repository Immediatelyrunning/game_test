using System.Numerics;
using game_test.input_manager;

namespace game_test.State_machine_floder
{
    internal class In_air_state : State
    {
        public In_air_state(State_machine state_Machine) : base(state_Machine, "In_air_state")
        {
        }

        public override void Update(float Deltatime)
        {
            In_air(Deltatime);
            base.Update(Deltatime);
        }

        public override void Change_state_to()
        {
            // Grounded 只由「脚下支撑」或「地图底边」置位，撞侧墙不会误判成落地
            if (Grounded && Hero.Velocity.Y >= 0f)
                Change_state("Move_state");
        }

        void In_air(float Deltatime)
        {
            float step = Deltatime * 60f;   // 同量纲：像素/帧
            float dir = 0f;
            if (Key_input.Is_key_donw(Keys.A)) dir -= 1f;
            if (Key_input.Is_key_donw(Keys.D)) dir += 1f;
            if (dir != 0f)
                Hero.Velocity += new Vector2(dir * Hero.acceleration * 0.3f * step, 0f);
            // 水平空气阻力由基类 Apply_friction 统一处理，这里不再重复乘 friction_air
        }
    }
}