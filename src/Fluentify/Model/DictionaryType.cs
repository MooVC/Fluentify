namespace Fluentify.Model
{
    using Valuify;

    /// <summary>
    /// Describes a dictionary that supports updates without mutating its source.
    /// </summary>
    [Valuify]
    internal sealed partial class DictionaryType
    {
        /// <summary>
        /// Gets or sets the concrete type used to create an empty dictionary.
        /// </summary>
        public string ConcreteType { get; set; }

        /// <summary>
        /// Gets the expression that creates an empty dictionary with default comparers.
        /// </summary>
        public string EmptyExpression => IsImmutable ? $"{ConcreteType}.Empty" : $"new {ConcreteType}()";

        /// <summary>
        /// Gets the pair type used for bulk updates.
        /// </summary>
        public string EntryType => $"global::System.Collections.Generic.KeyValuePair<{KeyType}, {ValueType}>";

        /// <summary>
        /// Gets or sets a value indicating whether updates return a new dictionary.
        /// </summary>
        public bool IsImmutable { get; set; }

        /// <summary>
        /// Gets or sets the cast that keeps calls with a dynamic key statically bound.
        /// </summary>
        public string KeyArgumentCast { get; set; }

        /// <summary>
        /// Gets or sets the type of the key parameter.
        /// </summary>
        public string KeyType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a key requires a runtime null check.
        /// </summary>
        public bool RequiresKeyGuard { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a value requires a runtime null check.
        /// </summary>
        public bool RequiresValueGuard { get; set; }

        /// <summary>
        /// Gets or sets the cast that keeps calls with a dynamic value statically bound.
        /// </summary>
        public string ValueArgumentCast { get; set; }

        /// <summary>
        /// Gets or sets the type of the value parameter.
        /// </summary>
        public string ValueType { get; set; }
    }
}