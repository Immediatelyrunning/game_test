using game_test.Main;
using game_test.Object_control_manager;
using game_test.Physics_2D;

namespace game_test
{
    /*
        在winforms中往右下角是增加坐标，然后一个对象的初始点在对象的左上角
     */
    public class Program
    {
        [STAThread]

        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            Main_play main_play = new();
        }
    }
}