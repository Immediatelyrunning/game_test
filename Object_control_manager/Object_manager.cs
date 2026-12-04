using game_test.Base_class_floder;
namespace game_test.Object_control_manager
{
    /// <summary>
    /// 实例管理器
    /// 自动注册，锁
    /// </summary>
    public class Object_manager
    {
        private readonly List<Base_class> _instances = new List<Base_class>();
        private readonly object _lock = new object();
        public Object_manager()
        {
            // 订阅静态事件，实例加载/卸载时自动加入或移除
            Base_class.OnLoad += Object_load;
            Base_class.OnUnload += Object_unload;
            //MessageBox.Show("实例管理器已创建");创建了
        }
        private void Object_load(Base_class instance)
        {
            lock (_lock)
            {
                if (!_instances.Contains(instance))
                {
                    _instances.Add(instance);
                    //MessageBox.Show("实例已加载");
                }
            }
        }
        private void Object_unload(Base_class instance)
        {
            lock (_lock)
            {
                _instances.Remove(instance);
            }
        }
        /// <summary>
        /// 获取当前实例列表的快照（避免更新时锁定集合过久）
        /// </summary>
        public List<Base_class> GetSnapshot()
        {
            lock (_lock)
            {
                return new List<Base_class>(_instances);
            }
        }
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _instances.Count;
                }
            }
        }
        public void Dispose()
        {
            Base_class.OnLoad -= Object_load;
            Base_class.OnUnload -= Object_unload;
        }
    }
}
