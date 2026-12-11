using game_test.Base_class_floder;
using game_test.Main;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace game_test.Object_control_manager
{
    /// <summary>
    /// 实例运行器，负责运行实例中Update(float deltaTime)里的方法
    /// </summary>
    public class Object_parallel_runner
    {
        private readonly Object_manager _mgr;
        private readonly int _workerCount;
        private readonly Task[] _workers;      // 固定数量，绝不每帧新建
        private readonly Barrier _frameBarrier; // 用 Barrier 做帧同步，比 WhenAll 分配少
        private volatile bool _running;
        private List<Base_class> _snapshot = new();
        private readonly CancellationTokenSource _cts = new();
        private readonly ConcurrentQueue<Exception> _errors = new();
        /// <summary>
        /// 创建实例多线程更新器
        /// </summary>
        /// <param name="mgr">实例管理器</param>
        /// <param name="workerCount">并行任务数，如无输入则默认为核心数</param>
        public Object_parallel_runner(Object_manager mgr, int? workerCount = null)
        {
            _mgr = mgr;
            _workerCount = workerCount ?? Math.Max(1, Environment.ProcessorCount - 1);
            _workers = new Task[_workerCount];
            _frameBarrier = new Barrier(_workerCount + 1); // +1 是主循环
        }
        private Task? _mainTask;
        public void Start()
        {
            _running = true;
            for (int i = 0; i < _workerCount; i++)
            {
                int id = i;
                _workers[i] = Task.Factory.StartNew(() => WorkerLoop(id),
                    TaskCreationOptions.LongRunning);
            }
            _mainTask = Task.Factory.StartNew(MainLoop, TaskCreationOptions.LongRunning);
        }
        public void Stop()
        {
            _running = false;
            _cts.Cancel();                              // 唤醒所有卡在 Barrier 的线程

            var all = new Task[_workerCount + 1];
            Array.Copy(_workers, all, _workerCount);
            all[_workerCount] = _mainTask!;
            try { Task.WaitAll(all, 1000); }
            catch (AggregateException) { /* 取消/超时属预期，不必弹框 */ }

            _frameBarrier.Dispose();                    // 线程退干净后再释放
            _cts.Dispose();
        }
        private void WorkerLoop(int id)
        {
            while (true)
            {
                // ① 等主循环发令；这里的 break 在 catch 中，合法
                try { _frameBarrier.SignalAndWait(_cts.Token); }
                catch (OperationCanceledException) { break; }

                var list = _snapshot;
                int total = list.Count;
                int start = (int)((long)total * id / _workerCount);
                int end = (int)((long)total * (id + 1) / _workerCount);
                float dt = _deltaTime;

                bool cancelled = false;

                try
                {
                    for (int i = start; i < end; i++)
                    {
                        try { list[i].Update(dt); }
                        catch (Exception ex) { _errors.Enqueue(ex); }   // 绝不弹 UI
                    }
                }
                finally
                {
                    // ② 无论更新是否抛异常，都必须报告完成，否则主循环永久卡死
                    try { _frameBarrier.SignalAndWait(_cts.Token); }
                    catch (OperationCanceledException) { cancelled = true; }  // 只记标志，不跳转
                }

                if (cancelled) break;   // ③ 跳出发生在 finally 之外，合法
            }
        }
        private float _deltaTime;
        private void MainLoop()
        {
            var sw = Stopwatch.StartNew();
            double last = 0;
            const double target = 1.0 / 60;

            while (_running)
            {
                double now = sw.Elapsed.TotalSeconds;
                _deltaTime = (float)(now - last);
                last = now;
                _snapshot = _mgr.GetSnapshot();   // 帧首唯一一次取表

                try
                {
                    _frameBarrier.SignalAndWait(_cts.Token);  // 放行
                    _frameBarrier.SignalAndWait(_cts.Token);  // 收齐
                }
                catch (OperationCanceledException) { break; }

                int delay = (int)((target - (sw.Elapsed.TotalSeconds - last)) * 1000);
                if (delay > 0) Thread.Sleep(delay);
                else Thread.Yield();
            }
        }
    }
}
