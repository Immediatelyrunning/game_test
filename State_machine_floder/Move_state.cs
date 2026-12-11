namespace game_test.State_machine_floder
{
    /// <summary>
    /// 地面状态：水平速度由 CharacterBody2 的 GroundSpeed 决定（基类统一写意图）。
    /// 这里只负责离地切状态，不再做重力/摩擦/积分/碰撞。
    /// </summary>
    internal class Move_state : State
    {
        public Move_state(State_machine state_Machine) : base(state_Machine, "Move_state") { }

        public override void Change_state_to()
        {
            if (!Grounded)
                Change_state("In_air_state");
        }
        public override void Update(float Deltatime)
        {
            base.Update(Deltatime);
        }
    }
}
