using System.Diagnostics;
using System.Runtime.InteropServices;
namespace game_test.input_manager
{
    /// <summary>
    /// 检测键盘按键状态的辅助类
    /// </summary>
    public static class Key_input
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(Keys vKey);
        public static bool Is_key_donw(Keys key)
        {
            return (GetAsyncKeyState(key) & 0x8000) != 0;
        }
        private static readonly Stopwatch _clock = Stopwatch.StartNew();
        // 键 -> 按下那一刻的时间戳（ms）
        private static readonly Dictionary<Keys, long> _pressStart = new();
        /// <summary>
        /// 按住时长（毫秒）。没按返回 0。
        /// 每次调用都会自动维护"按下时刻"，松手后自动清除。
        /// </summary>
        public static long Get_hold_time_ms(Keys key)
        {
            // 没按：清掉记录，返回 0
            if ((GetAsyncKeyState(key) & 0x8000) == 0)
            {
                _pressStart.Remove(key);
                return 0;
            }
            // 按着：第一次看到就记开始时刻
            if (!_pressStart.TryGetValue(key, out long start))
            {
                start = _clock.ElapsedMilliseconds;
                _pressStart[key] = start;
            }
            return _clock.ElapsedMilliseconds - start;
        }
    }
}
