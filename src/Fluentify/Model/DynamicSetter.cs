namespace Fluentify.Model
{
    using System;
    using System.Collections.Generic;
    using Valuify;

    /// <summary>
    /// Describes the single argument accepted by an instance setter.
    /// </summary>
    [Valuify]
    internal sealed partial class DynamicSetter
    {
        /// <summary>
        /// Gets or sets the type parameters inferred from the argument.
        /// </summary>
        public IReadOnlyList<Generic> Generics { get; set; } = Array.Empty<Generic>();

        /// <summary>
        /// Gets or sets a value indicating whether this overload accepts every value.
        /// </summary>
        public bool IsCatchAll { get; set; }

        /// <summary>
        /// Gets or sets the qualified parameter type.
        /// </summary>
        public string ParameterType { get; set; } = string.Empty;
    }
}