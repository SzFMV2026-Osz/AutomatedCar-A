using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Avalonia.Input;

namespace AutomatedCar.ACC
{
    public sealed class KeyboardAccCommandSource : IAccCommandSource
    {
        private readonly Func<Key, bool> isKeyDown;
        private readonly Func<bool> isActiveCar;
        private readonly AccKeyBindings keys;
        private readonly HashSet<Key> downLastTime = new HashSet<Key>();

        public KeyboardAccCommandSource(Func<bool> isActiveCar)
            : this(global::AutomatedCar.Keyboard.IsKeyDown, isActiveCar, AccKeyBindings.Default)
        {
        }

        public KeyboardAccCommandSource(Func<Key, bool> isKeyDown, Func<bool> isActiveCar, AccKeyBindings keys = null)
        {
            this.isKeyDown = isKeyDown ?? throw new ArgumentNullException(nameof(isKeyDown));
            this.isActiveCar = isActiveCar ?? throw new ArgumentNullException(nameof(isActiveCar));
            this.keys = keys ?? AccKeyBindings.Default;
        }

        public AccCommands Poll()
        {
            // the history is updated for the inactive car too, so a held key does not fire after F5/F6
            bool toggle = this.WentDown(this.keys.Toggle);
            bool up = this.WentDown(this.keys.SpeedUp);
            bool down = this.WentDown(this.keys.SpeedDown);
            bool gap = this.WentDown(this.keys.CycleTimeGap);

            return this.isActiveCar() ? new AccCommands(toggle, up, down, gap) : AccCommands.None;
        }

        private bool WentDown(IReadOnlyList<Key> keys)
        {
            bool pressed = false;
            foreach (var key in keys)
            {
                bool down = this.isKeyDown(key);
                if (down && !this.downLastTime.Contains(key))
                {
                    pressed = true;
                }

                if (down)
                {
                    this.downLastTime.Add(key);
                }
                else
                {
                    this.downLastTime.Remove(key);
                }
            }

            return pressed;
        }
    }
}
