namespace Fluentify.Model
{
    using Valuify;

    /// <summary>
    /// The definition of the <see cref="Kind"/> type, which is used to capture information relating to a the data type.
    /// </summary>
    [Valuify]
    internal sealed partial class Kind
    {
        /// <summary>
        /// Denotes a Kind that has not been configured.
        /// </summary>
        public static readonly Kind Unspecified = new Kind();

        /// <summary>
        /// Gets or sets the key, value and copy semantics of a supported dictionary.
        /// </summary>
        public DictionaryType Dictionary { get; set; }

        /// <summary>
        /// Gets or sets the data type associated with member of the <see cref="Type"/> when the <see cref="Pattern"/>
        /// is anything other than <see cref="Pattern.Scalar"/>.
        /// </summary>
        /// <value>
        /// The data type associated with member of the <see cref="Type"/> when the <see cref="Pattern"/>
        /// is anything other than <see cref="Pattern.Scalar"/>.
        /// </value>
        public Type Member { get; set; } = Type.Unspecified;

        /// <summary>
        /// Gets or sets the complete params array type when each element is itself an array.
        /// </summary>
        public string NestedArrayType { get; set; }

        /// <summary>
        /// Gets or sets the pattern associated with the data type represented by the <see cref="Kind"/>.
        /// </summary>
        /// <value>
        /// The pattern associated with the data type represented by the <see cref="Kind"/>.
        /// </value>
        public Pattern Pattern { get; set; } = Pattern.Scalar;

        /// <summary>
        /// Gets or sets a value indicating whether adding an element requires the collection interface.
        /// </summary>
        public bool RequiresInterfaceAdd { get; set; }

        /// <summary>
        /// Gets or sets the data type associated with the kind.
        /// </summary>
        /// <value>
        /// The data type associated with the kind.
        /// </value>
        public Type Type { get; set; } = Type.Unspecified;

        /// <inheritdoc/>
        public override string ToString()
        {
            return Type.ToString();
        }

        public string ToString(bool includeNullability)
        {
            return Type.ToString(includeNullability);
        }
    }
}