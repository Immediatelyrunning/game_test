using game_test.Main;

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
            //Object_manager object_Manager = new();
            //Object_parallel_runner object_Control_Manager = new(object_Manager);
            ApplicationConfiguration.Initialize();
            Main_play main_play = new();
            main_play.Load_end();
        }
    }
}