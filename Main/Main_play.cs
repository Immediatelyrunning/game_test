using game_test.Base_class_floder;
using game_test.Character_file;
using game_test.Forms;
using game_test.Item;
using game_test.Map;
using game_test.Object_control_manager;
using game_test.Physics_2D;
using System.Diagnostics;
using System.Drawing;
using System.Numerics;

namespace game_test.Main
{
    /// <summary>
    /// 游戏主控（Physics2D 全接入版）。
    ///
    /// 【单一顺序点】所有「写物理 → 读物理」都串在 PhysicsWorld2D 的两个钩子上：
    ///   BeforeStep（物理 worker，帧首）：ConsumeIntent + 区块群同步（可安全增删刚体）
    ///   Step                         ：固定步长求解
    ///   OnPostStep（物理 worker）      ：CharacterBody2 回写 Character.Position/Velocity
    ///   AfterStep （物理 worker，帧末）：BeginInvoke 到 UI 线程更新相机 / Invalidate
    ///
    /// State_machine 的 Timer 只在自己线程写「意图缓冲」，不碰 Character 和刚体速度。
    /// 因此 Character.Position 只有一个写者，跨线程不会撕裂。
    ///
    /// 【注意】Main_play 保留 : Base_class，但刻意【不再调 Load()】：
    /// 隐式 base() 发生在 Play_load() 之前（那时 Object_manager 还不存在，注册不上），
    /// 不显式 Load 就不会被 runner 单独调度，避免相机和物理并行。
    /// </summary>
    public class Main_play : Base_class
    {
        Object_manager object_manager;
        Object_parallel_runner object_parallel_runner;
        internal Map_creator_and_manager map_creator_and_manager;
        public Character Character;
        internal Dictionary<Vector2, Base_block> blocks;

        // ===== 物理世界（唯一驱动者，构造即注册进 Object_manager）=====
        public Physics_world_2D physics_world;
        /// <summary>角色刚体：状态机写意图、物理帧末回写旧数据模型。</summary>
        public CharacterBody2 HeroBody;

        public Game_form _view;
        readonly Stopwatch _clock = new Stopwatch();

        public Main_play()
        {
            // ① 必须最先：Object_manager 订阅 Base_class.OnLoad，
            //    之后 new PhysicsWorld2D 才能自动进 runner 的 snapshot。
            Play_load();

            _view = new Game_form(this);
            Character = new();

            // ② World 先建（此时 OnLoad 已有订阅者 → 自动进 runner）
            physics_world = new Physics_world_2D
            {
                Gravity = new Vector2(0f, 980f),       // px/s²
                VelocityIterations = 8,
                PositionIterations = 3
            };

            // ③ 地图管理器注入 World；它的构造函数内部已调 Create_blocks()，这里别重复调
            map_creator_and_manager = new Map_creator_and_manager(64, 64, physics_world);

            BuildPhysicsScene();

            // ④ 角色刚体：Character.Position 是左上角，构造里自动换算成质心
            HeroBody = (CharacterBody2)physics_world.Add(new CharacterBody2(Character));
            Character.PhysicsBody = HeroBody;
            Character.StartStateMachine();     // PhysicsBody 赋值之后才能建状态机

            // ⑤ 首次按角色位置加载周围 3×3 区块（每个方块生成即成为 StaticBody2）
            map_creator_and_manager.SyncAround(HeroBody.Position);
            blocks = map_creator_and_manager.Block_now.blocks;

            // ⑥ 帧首：消费输入意图 + 滞回区块同步。传刚体质心，不读 Character，无竞争。
            physics_world.BeforeStep = () =>
            {
                HeroBody.ConsumeIntent();
                map_creator_and_manager.SyncAround(HeroBody.Position);
            };

            // ⑦ 帧末：物理全部写完，再回到 UI 线程更新相机
            physics_world.AfterStep = () =>
            {
                if (!_view.IsHandleCreated) return;
                _view.BeginInvoke(new Action(() =>
                {
                    _view.UpdateCamera(Physics_world_2D.FixedDt);
                    _view.Invalidate();
                }));
            };

            // 不调 Load()：Main_play 不进 runner，相机只由 AfterStep 驱动
            Application.Run(_view);
        }

        void BuildPhysicsScene()
        {
            var map = map_creator_and_manager.map_size;   // (6144, 6144)

            // 新引擎没有 WorldBounds 字段，用四块静态墙封边。
            // 别拿 Block.Block_restangle 当墙 —— 那是 1024×1024 的整块区块，会变实心。
            const float T = 40f;
            physics_world.AddStaticRect(new RectangleF(-T, -T, map.X + 2 * T, T));
            physics_world.AddStaticRect(new RectangleF(-T, map.Y, map.X + 2 * T, T));
            physics_world.AddStaticRect(new RectangleF(-T, 0f, T, map.Y));
            physics_world.AddStaticRect(new RectangleF(map.X, 0f, T, map.Y));

            // 几个掉落箱子：打开窗口就能看到求解器在跑（堆叠 / 翻滚 / 落地）
            for (int i = 0; i < 5; i++)
                physics_world.AddRect(
                    new RectangleF(300f + i * 62f, 60f + i * 30f, 44f, 44f),
                    new Material2(1f, 0.5f, 0.15f));
        }

        /// <summary>不会被 runner 调用（本类未显式 Load）。保留仅为兼容旧调用点。</summary>
        public override void Update(float Deltatime) { /* 相机已迁到 physics_world.AfterStep */ }

        public static Action? Load_finished;
        public void Load_end() => Load_finished?.Invoke();

        void Play_load()
        {
            object_manager = new Object_manager();
            object_parallel_runner = new(object_manager);
            object_parallel_runner.Start();
            _clock.Start();
        }
    }
}
