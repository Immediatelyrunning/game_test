namespace game_test.State_machine_floder
{
    /// <summary>
    /// 空中状态：加速慢、几乎不刹车 —— 跳跃中保留起跳时的水平动量，
    /// 这是「加速度 + velocity」最直观的体感。落地后由 Move_state 的 Deceleration 接管。
    /// </summary>
    internal class In_air_state : State
    {
        public In_air_state(State_machine state_Machine) : base(state_Machine, "In_air_state") { }

        protected override float Acceleration => 3000f;    // 空中操控明显弱于地面
        protected override float Deceleration => 1000f;    // 松键也几乎不减速
        protected override float MaxSpeed => 660f;

        public override void Change_state_to()
        {
            if (Grounded && Hero.Velocity.Y >= 0f)
                Change_state("Move_state");
        }
    }
}
