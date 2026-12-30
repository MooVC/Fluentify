namespace Fluentify.Model
{
    using System;
    using System.Collections.Generic;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Valuify;

    /// <summary>
    /// The definition of the <see cref="Property"/> type, which is used to capture information relating to a property
    /// that is to be supported through a fluent extension.
    /// </summary>
    [Valuify]
    internal sealed partial class Property
    {
        /// <summary>
        /// Gets or sets the declared accessibility modifier for the property as defined within the subject.
        /// </summary>
        /// <value>
        /// The declared accessibility modifier for the property as defined within the subject.
        /// </value>
        public Accessibility Accessibility { get; set; } = Accessibility.Public;

        /// <summary>
        /// Gets or sets the optional name of the method that empties the collection.
        /// </summary>
        public string ClearDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the descriptor to use for the extensions associated with the <see cref="Property"/>.
        /// </summary>
        /// <value>
        /// The descriptor to use for the extensions associated with the <see cref="Property"/>.
        /// </value>
        public string Descriptor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the descriptor specifies any collection operations.
        /// </summary>
        public bool HasCollectionOptions { get; set; }

        /// <summary>
        /// Gets or sets the property kind, based on the type defined within the subject.
        /// </summary>
        /// <value>
        /// The property kind, based on the type defined within the subject.
        /// </value>
        public Kind Kind { get; set; } = Kind.Unspecified;

        /// <summary>
        /// Gets or sets a value indicating whether or not the property has been annotated with the Ignore attribute.
        /// </summary>
        /// <value>
        /// A value indicating whether or not the property has been annotated with the Ignore attribute.
        /// </value>
        public bool IsIgnored { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not the property has been annotated with the Hide attribute.
        /// </summary>
        /// <value>
        /// A value indicating whether or not the property has been annotated with the Hide attribute.
        /// </value>
        public bool IsHidden { get; set; }

        /// <summary>
        /// Gets or sets the name of the property as defined within the subject.
        /// </summary>
        /// <value>
        /// The name of the property as defined within the subject.
        /// </value>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional name of the method that removes a dictionary entry.
        /// </summary>
        public string RemoveDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the optional name of the method that replaces the collection.
        /// </summary>
        public string ReplaceDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the optional name of the method that inserts or replaces a dictionary entry.
        /// </summary>
        public string SetDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the shortcuts that update this property.
        /// </summary>
        public IReadOnlyList<Shortcut> Shortcuts { get; set; } = Array.Empty<Shortcut>();

        /// <summary>
        /// Gets or sets a value indicating whether the property or its elements opt out of automatic initialization.
        /// </summary>
        public bool SkipsAutoInitialization { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a value assigned to the property should throw when it is null.
        /// </summary>
        /// <value>
        /// A value indicating whether a value assigned to the property should throw when it is null.
        /// </value>
        public bool ThrowsWhenValueIsNull { get; set; }

        /// <summary>
        /// Gets or sets the argument name used by the setter and shortcuts that call it.
        /// </summary>
        public string ValueParameter { get; set; } = "value";

        internal string Identifier => SyntaxFacts.GetKeywordKind(Name) == SyntaxKind.None ? Name : $"@{Name}";

        internal bool SupportsValueUpdate => Kind.Pattern == Pattern.Scalar || (Kind.Dictionary != default && HasCollectionOptions);
    }
}