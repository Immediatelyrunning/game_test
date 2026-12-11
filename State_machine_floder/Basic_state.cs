namespace game_test.State_machine_floder
{
    /// <summary>
    /// 兜底状态：不做任何移动，只按物理结算后的接地姿态把角色分派到 Move / In_air。
    /// 输入意图由基类 State.Update 统一写入，首帧也照样生效。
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
