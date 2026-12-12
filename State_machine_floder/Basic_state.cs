namespace game_test.State_machine_floder
{
    /// <summary>
    /// 兜底状态：用基类默认加速度参数，只按接地姿态分派到 Move / In_air。
    /// Move() 与输入意图由基类 State.Update 统一执行，首帧也照样生效。
    /// </summary>
    internal class Basic_state : State
    {
        public Basic_state(State_machine state_Machine) : base(state_Machine, "Basic_state") { }

        public override void Change_state_to()
        {
            Change_state(Grounded ? "Move_state" : "In_air_state");
        }
    }
}
