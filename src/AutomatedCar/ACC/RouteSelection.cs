using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutomatedCar.ACC
{
    public static class RouteSelection
    {
        // --routes oval_acc or --routes=oval_acc, without it the map's own route file
        public static string Resolve(IReadOnlyList<string> args, string mapName)
        {
            if (args == null)
            {
                return mapName;
            }

            for (int i = 0; i < args.Count; i++)
            {
                string arg = args[i] ?? string.Empty;
                string value = null;

                if (arg.StartsWith("--routes=", StringComparison.OrdinalIgnoreCase))
                {
                    value = arg.Substring("--routes=".Length);
                }
                else if (arg.Equals("--routes", StringComparison.OrdinalIgnoreCase))
                {
                    value = i + 1 < args.Count ? args[i + 1] : null;
                    if (value == null)
                    {
                        throw new ArgumentException("Missing value after --routes.");
                    }
                }

                if (value != null)
                {
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new ArgumentException("The --routes value must not be empty.");
                    }

                    return value.Trim().ToLowerInvariant();
                }
            }

            return mapName;
        }
    }
}
