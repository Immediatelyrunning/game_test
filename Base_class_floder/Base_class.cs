using game_test.Interface;
using System.Numerics;
namespace game_test.Base_class_floder
{
    /// <summary>
    /// 基类,创建时自动注册到Object_manager中,销毁时自动注销
    /// </summary>
    public abstract class Base_class:IThread_update
    {
        public string Name { get; set; } = "Base_class";
        /// <summary>
        /// 世界绝对位置，默认(0,0)
        /// </summary>
        public Vector2 Position { get; set; } = new Vector2(0, 0);
        /// <summary>
        /// 最好不要把base删掉，不然就没有自动注册了
        /// </summary>
        public Base_class()
        {
            Load();
        }
        /// <summary>
        /// 加载事件，使用Load函数触发
        /// </summary>
        public static event Action<Base_class>? OnLoad;
        /// <summary>
        /// 卸载事件，使用Unload函数触发
        /// </summary>
        public static event Action<Base_class>? OnUnload;
        /// <summary>
        /// 具体游戏实现
        /// </summary>
        /// <param name="Deltatime">帧率</param>
        public virtual void Update(float Deltatime)
        {
        }
        public virtual void Load()
        {
            OnLoad?.Invoke(this);
        }
        public virtual void Unload()
        {
            OnUnload?.Invoke(this);
        }
    }
}
