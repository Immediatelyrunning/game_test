using System;
using System.Collections.Generic;
using System.Text;

namespace game_test.Base_class_floder
{
    internal class Base_class_test:Base_class
    {
        int time = 0;
        public Base_class_test() : base()
        {

        }
        public override void Update(float Deltatime)
        {
            base.Update(Deltatime);
            time++;
            if (time>120)
            {
                MessageBox.Show("120");
                time = 0;
            }
        }
    }
}
