namespace game_test.State_machine_floder
{
    /// <summary>
    /// 地面状态：起步快、刹车干脆。惯性由基类 Move() 的 v += a*dt 产生，
    /// 累积基准存在 Body.ScriptVelocity（物理侧发布），切状态不会断。
    /// 改手感就调这三个数。
    /// </summary>
    internal class Move_state : State
    {
        public Move_state(State_machine state_Machine) : base(state_Machine, "Move_state") { }

        protected override float Acceleration => 4000f;   // px/s²：约 0.13s 加到 260
        protected override float Deceleration => 2000f;   // px/s²：松键约 0.09s 停住
        protected override float MaxSpeed => 560f;

        public override void Change_state_to()
        {
            if (!Grounded)
                Change_state("In_air_state");
        }
        // 不 override Update：Move() 统一在基类，子状态只管切状态与参数。
    }
}
