using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.Forms;
using game_test.Item;
using game_test.Map;
using game_test.Object_control_manager;
using System.Diagnostics;
using System.Numerics;
using System.Reflection.Metadata;
namespace game_test.Main
{
    /// <summary>
    /// 游戏主线程
    /// </summary>
    public class Main_play : Base_class
    {
        Object_manager object_manager;
        Object_parallel_runner object_parallel_runner;
        internal Map_creator_and_manager map_creator_and_manager;
        bool Is_paltform_around = false;//是否平台在角色周围
        public Character Character;
        internal Dictionary<Vector2, Base_block> blocks;
        public Game_form _view;          // 渲染窗口
        readonly Stopwatch _clock = new Stopwatch();
        double _accumulator;       // 固定时间步累加器
        public Main_play()
        {
            Play_load();
            _view = new Game_form(this);
            Character = new(this);
            map_creator_and_manager = new Map_creator_and_manager(6, 6);
            map_creator_and_manager.Create_blocks();
            map_creator_and_manager.Get_where_block(Character.Position).Load();
            blocks = map_creator_and_manager.Get_where_block(Character.Position).blocks;
            Load();
            Application.Run(_view);
        }
        /// <summary>
        /// 游戏逻辑主循环
        /// </summary>
        public override void Update(float Deltatime)
        {
            Game_loop();
            //MessageBox.Show("  666  ");
        }
        void Game_loop()
        {
            // 真实帧时长，卡住也不会"慢动作穿墙"
            float raw = (float)_clock.Elapsed.TotalSeconds;
            _clock.Restart();
            if (raw > 0.25f) raw = 0.25f;
            _accumulator += raw;
            // 摄像机用真实 dt 插值，跟着渲染走才顺滑
            _view.UpdateCamera(raw);
            _view.Invalidate();     // 只标记脏区，不立刻画
        }
        public static Action? Load_finished;
        public void Load_end()
        {
            Load_finished?.Invoke();
        }
        void Play_load()
        {

            object_manager = new Object_manager();
            object_parallel_runner = new(object_manager);
            object_parallel_runner.Start();

            _clock.Start();

        }
    }
}
