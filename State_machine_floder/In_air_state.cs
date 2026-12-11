namespace game_test.State_machine_floder
{
    /// <summary>
    /// 空中状态：水平速度由 CharacterBody2 的 AirSpeed 决定（空中操控略弱于地面）。
    /// Grounded 只由脚下射线 / 接触置位，撞侧墙不会误判成落地。
    /// </summary>
    internal class In_air_state : State
    {
        public In_air_state(State_machine state_Machine) : base(state_Machine, "In_air_state") { }

        public override void Change_state_to()
        {
            if (Grounded && Hero.Velocity.Y >= 0f)
                Change_state("Move_state");
        }
    }
}
