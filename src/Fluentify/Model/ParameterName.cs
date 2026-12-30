namespace Fluentify.Model
{
    using System.Collections.Generic;

    internal static class ParameterName
    {
        internal static string Available(ISet<string> reserved, string name)
        {
            string candidate = name;
            int suffix = 1;

            while (reserved.Contains(candidate))
            {
                candidate = $"{name}{suffix++}";
            }

            return candidate;
        }
    }
}