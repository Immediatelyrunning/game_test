using game_test.Base_class_floder;
using game_test.Map;

namespace game_test.Event
{

    internal class Block_changed_event:Base_class
    {
        public EventHandler Block_changed;

        public Block Block
        {
            get;
            set
            {
                if (value == null)
                {
                    return;
                }
                else if (!value.Equals(field))
                {
                    Block_changed.Invoke(this, EventArgs.Empty);
                    field = value;
                }
            }
        } = new(0, 0);
    }
}
