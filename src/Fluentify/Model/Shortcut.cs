namespace Fluentify.Model
{
    using System;
    using System.Collections.Generic;
    using Valuify;

    /// <summary>
    /// Describes a validated shortcut for a scalar or collection property.
    /// </summary>
    [Valuify]
    internal sealed partial class Shortcut
    {
        /// <summary>
        /// Gets or sets the name of the property to configure after assigning the value.
        /// </summary>
        public string Configure { get; set; }

        /// <summary>
        /// Gets or sets the qualified name of the collection element's extension class.
        /// </summary>
        public string ElementExtensions { get; set; }

        /// <summary>
        /// Gets or sets the expression that supplies the value.
        /// </summary>
        public string Expression { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the expression refers to a member inferred from the property type.
        /// </summary>
        public bool IsNamedValue { get; set; }

        /// <summary>
        /// Gets or sets the generated method name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the element properties in the order requested by the caller.
        /// </summary>
        public IReadOnlyList<Property> Parameters { get; set; } = Array.Empty<Property>();
    }
}