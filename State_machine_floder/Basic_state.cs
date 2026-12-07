namespace game_test.State_machine_floder
{
    /// <summary>
    /// 兜底状态：不做输入，只按物理结算后的接地姿态把角色分派到 Move_state / In_air_state。
    /// </summary>
    internal class Basic_state : State
    {
        public Basic_state(State_machine state_Machine) : base(state_Machine, "Basic_state")
        {
        }
        public override void Update(float Deltatime)
        {
            base.Update(Deltatime); // 首帧也要走物理结算，否则角色初始时完全不动
        }
        public override void Change_state_to()
        {
            Change_state(Grounded ? "Move_state" : "In_air_state");
        }
    }
}
