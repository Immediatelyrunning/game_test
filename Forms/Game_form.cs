using game_test.Character_file;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
namespace game_test.Forms
{
    /// <summary>
    /// 代表游戏主窗口的 Windows 窗体，用于承载游戏界面和交互逻辑。
    /// </summary>
    /// <remarks>为部分类，控件初始化由窗体设计器生成（构造函数调用 InitializeComponent）。建议在其他部分类或事件处理方法中实现业务逻辑与事件订阅。</remarks>
    public partial class Game_form : Form
    {
        Play play;
        /// <summary>
        /// 摄像机
        /// </summary>
        Camera camera=new Camera();
        public Game_form(Play play)
        {
            this.play= play;
            InitializeComponent();
        }
    }
}
