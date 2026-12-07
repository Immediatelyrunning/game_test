using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.Forms;
using game_test.Map;
using game_test.Object_control_manager;
using game_test.State_machine_floder;
namespace game_test.Main
{
    /// <summary>
    /// 游戏主线程
    /// </summary>
    public class Main_play : Base_class
    {
        /// <summary>
        /// 状态机要写在地图生成后面
        /// 连接到character类后自动运行
        /// </summary>
        State_machine state_machine;
        Object_manager object_manager;
        Object_parallel_runner object_parallel_runner;
        internal Map_creator_and_manager map_creator_and_manager;
        bool Is_paltform_around = false;//是否平台在角色周围
        public Character Character;
        //internal Dictionary<Vector2, Base_block> blocks=>map_creator_and_manager.Get_where_block(Character.Position).blocks;
        public Game_form _view;          // 渲染窗口
        public Main_play()
        {
            object_manager = new Object_manager();
            _view = new Game_form(this);
            Character = new(this);
            map_creator_and_manager = new Map_creator_and_manager(6, 6, Character);
            state_machine = new State_machine(Character);
            //map_creator_and_manager.Create_blocks();
            //map_creator_and_manager.Block_now.Load_block();
            Load(); 
            object_parallel_runner = new(object_manager);
            object_parallel_runner.Start();
            Application.Run(_view);
        }
        /// <summary>
        /// 游戏逻辑主循环
        /// </summary>
        public override void Update(float Deltatime)
        {
            Game_loop(Deltatime);
        }
        void Game_loop(float Deltatime)
        {
            _view.UpdateCamera(Deltatime);
            _view.Invalidate();     // 只标记脏区，不立刻画
        }
        public static Action? Load_finished;
        public void Load_end()
        {
            Load_finished?.Invoke();
        }
    }
}
