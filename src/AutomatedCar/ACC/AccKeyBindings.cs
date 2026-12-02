using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Avalonia.Input;

namespace AutomatedCar.ACC
{
    public sealed record AccKeyBindings(
        IReadOnlyList<Key> Toggle,
        IReadOnlyList<Key> SpeedUp,
        IReadOnlyList<Key> SpeedDown,
        IReadOnlyList<Key> CycleTimeGap)
    {
        // C is a proposal
        public static AccKeyBindings Default { get; } = new AccKeyBindings(
            new[] { Key.C },
            new[] { Key.Add, Key.OemPlus },
            new[] { Key.Subtract, Key.OemMinus },
            new[] { Key.T });
    }
}
