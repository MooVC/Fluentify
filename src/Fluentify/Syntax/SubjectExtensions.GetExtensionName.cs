namespace Fluentify.Syntax
{
    using System.Collections.Generic;
    using System.Linq;
    using Fluentify.Model;
    using Light.GuardClauses;
    using static Fluentify.Syntax.SubjectExtensions_Resources;

    internal static partial class SubjectExtensions
    {
        /// <summary>
        /// Gets the generated extension class name for the <paramref name="subject"/>.
        /// </summary>
        /// <param name="subject">The <see cref="Subject"/> for which the extension class name is required.</param>
        /// <returns>The generated extension class name for <paramref name="subject"/>.</returns>
        public static string GetExtensionClassName(this Subject subject)
        {
            _ = subject.MustNotBeNull(message: GetExtensionClassNameSubjectRequired);

            IEnumerable<string> names = subject.Nesting
                .Select(nesting => nesting.Name)
                .Append(subject.Name)
                .Append("Extensions");

            return string.Concat(names);
        }
    }
}