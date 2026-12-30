namespace Fluentify.Syntax
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;

    internal static partial class PropertyExtensions
    {
        internal static HashSet<string> GetReservedNames(Subject subject)
        {
            IEnumerable<string> parameters = subject.Nesting
                .SelectMany(parent => parent.Generics)
                .Concat(subject.Generics)
                .Select(parameter => parameter.Name);

            return new HashSet<string>(parameters, StringComparer.Ordinal) { "subject" };
        }
    }
}