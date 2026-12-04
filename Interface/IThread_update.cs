using System;
using System.Collections.Generic;
using System.Text;

namespace game_test.Interface
{
    /// <summary>
    /// 基类接口，此接口实现多线程
    /// </summary>
    public interface IThread_update
    {
        public void Update(float Deltatime);
    }
}
