using game_test.input_manager;
using System.Numerics;
namespace game_test.State_machine_floder
{
    internal class In_air_state : State
    {
        public In_air_state(State_machine state_Machine) : base(state_Machine, "In_air_state")
        {
        }
        public override void Update()
        {
            // 在空中状态下的逻辑
            In_air();
            Change_state_to();
            base.Update();
        }
        public void Change_state_to()
        {
            if (Is_colliding || Hero.Is_character_on_ground())
            {
                Change_state("Move_state");
            }
        }
        void In_air()
        {
            Vector2 velocity = new Vector2(0, 0);
            if (Key_input.Is_key_donw(Keys.A))
            {
                if (Math.Abs(Hero.Velocity.X) > Hero.Max_speed)//限制最大速度
                {
                }
                else
                {
                    velocity.X -= Hero.acceleration * 0.3f; // 在空中时
                    Hero.Velocity += velocity;
                    Hero.Velocity*=new Vector2(Hero.friction_air,1);
                }
            }
            if (Key_input.Is_key_donw(Keys.D))
            {
                if (Math.Abs(Hero.Velocity.X) > Hero.Max_speed)
                {
                }
                else
                {
                    velocity.X += Hero.acceleration * 0.3f; // 在空中时
                    Hero.Velocity += velocity;
                    Hero.Velocity *= new Vector2(Hero.friction_air,1);
                }
            }
        }
    }
}
