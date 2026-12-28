namespace Fluentify.Snippets;

public static partial class Classes
{
    public const string SingleGenericContent = """
        namespace Fluentify.Classes.Testing
        {
            using System.Collections;

            [Fluentify]
            public sealed class SingleGeneric<T>
                where T : IEnumerable
            {
                public int Age { get; set; }

                public string Name { get; set; }

                public T Attributes { get; set; }
            }
        }
        """;

    public static readonly Declared SingleGeneric;

    public static readonly Generated SingleGenericWithAgeExtensions = new(
        SingleGenericWithAgeExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SingleGenericExtensions.WithAge");

    public static readonly Generated SingleGenericWithAttributesExtensions = new(
        SingleGenericWithAttributesExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SingleGenericExtensions.WithAttributes");

    public static readonly Generated SingleGenericWithNameExtensions = new(
        SingleGenericWithNameExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SingleGenericExtensions.WithName");

    public static readonly Generated SingleGenericWithExtensions = new(
        SingleGenericWithExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SingleGenericExtensions.With");

    private const string SingleGenericWithAgeExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SingleGenericExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SingleGeneric<T> WithAge<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, int value)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    return new global::Fluentify.Classes.Testing.SingleGeneric<T>
                    {
                        Age = value,
                        Attributes = subject.Attributes,
                        Name = subject.Name,
                    };
                }
            }
        }
        """;

    private const string SingleGenericWithAttributesExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SingleGenericExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SingleGeneric<T> WithAttributes<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, T instance, global::System.Func<T, T> builder)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    instance = builder(instance);

                    return subject.WithAttributes(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SingleGeneric<T> WithAttributes<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, global::System.Func<T, T> builder)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    var instance = subject.Attributes;

                    if (global::System.Object.ReferenceEquals(instance, null))
                    {
                        throw new global::System.NotSupportedException("The builder requires an existing instance because this property cannot be initialized automatically.");
                    }

                    instance = builder(instance);

                    return subject.WithAttributes(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SingleGeneric<T> WithAttributes<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, T value)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    global::Fluentify.Internal.Extensions.ThrowIfNull(value, "value");

                    return new global::Fluentify.Classes.Testing.SingleGeneric<T>
                    {
                        Age = subject.Age,
                        Attributes = value,
                        Name = subject.Name,
                    };
                }
            }
        }
        """;

    private const string SingleGenericWithNameExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SingleGenericExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SingleGeneric<T> WithName<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, string value)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    global::Fluentify.Internal.Extensions.ThrowIfNull(value, "value");

                    return new global::Fluentify.Classes.Testing.SingleGeneric<T>
                    {
                        Age = subject.Age,
                        Attributes = subject.Attributes,
                        Name = value,
                    };
                }
            }
        }
        """;

    private const string SingleGenericWithExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SingleGenericExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                internal static global::Fluentify.Classes.Testing.SingleGeneric<T> With<T>(this global::Fluentify.Classes.Testing.SingleGeneric<T> subject, global::System.Func<int> age = default, global::System.Func<T> attributes = default, global::System.Func<string> name = default)
                    where T : global::System.Collections.IEnumerable
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    var ageValue = global::System.Object.ReferenceEquals(age, null) ? subject.Age : age();
                    var attributesValue = global::System.Object.ReferenceEquals(attributes, null) ? subject.Attributes : attributes();
                    var nameValue = global::System.Object.ReferenceEquals(name, null) ? subject.Name : name();

                    global::Fluentify.Internal.Extensions.ThrowIfNull(attributesValue, "attributes");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(nameValue, "name");

                    return new global::Fluentify.Classes.Testing.SingleGeneric<T>
                    {
                        Age = ageValue,
                        Attributes = attributesValue,
                        Name = nameValue,
                    };
                }
            }
        }
        """;
}