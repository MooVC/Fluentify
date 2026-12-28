namespace Fluentify.Snippets;

public static partial class Classes
{
    public const string SkipAutoInitializationOnTypeContent = """
        namespace Fluentify.Classes.Testing
        {
            [Fluentify]
            public sealed class SkipAutoInitializationOnType
            {
                public int Age { get; set; }

                public Dependent Dependency { get; set; }

                [SkipAutoInitialization]
                public sealed class Dependent
                {
                    public string Name { get; set; }
                }
            }
        }
        """;

    public static readonly Declared SkipAutoInitializationOnType;

    public static readonly Generated SkipAutoInitializationOnTypeWithAgeExtensions = new(
        SkipAutoInitializationOnTypeWithAgeExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SkipAutoInitializationOnTypeExtensions.WithAge");

    public static readonly Generated SkipAutoInitializationOnTypeWithDependencyExtensions = new(
        SkipAutoInitializationOnTypeWithDependencyExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SkipAutoInitializationOnTypeExtensions.WithDependency");

    public static readonly Generated SkipAutoInitializationOnTypeWithExtensions = new(
        SkipAutoInitializationOnTypeWithExtensionsContent,
        typeof(ClassGenerator),
        "Fluentify.Classes.Testing.SkipAutoInitializationOnTypeExtensions.With");

    private const string SkipAutoInitializationOnTypeWithAgeExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SkipAutoInitializationOnTypeExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SkipAutoInitializationOnType WithAge(this global::Fluentify.Classes.Testing.SkipAutoInitializationOnType subject, int value)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    return new global::Fluentify.Classes.Testing.SkipAutoInitializationOnType
                    {
                        Age = value,
                        Dependency = subject.Dependency,
                    };
                }
            }
        }
        """;

    private const string SkipAutoInitializationOnTypeWithDependencyExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SkipAutoInitializationOnTypeExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SkipAutoInitializationOnType WithDependency(this global::Fluentify.Classes.Testing.SkipAutoInitializationOnType subject, global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent instance, global::System.Func<global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent, global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent> builder)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    instance = builder(instance);

                    return subject.WithDependency(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SkipAutoInitializationOnType WithDependency(this global::Fluentify.Classes.Testing.SkipAutoInitializationOnType subject, global::System.Func<global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent, global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent> builder)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    var instance = subject.Dependency;

                    if (global::System.Object.ReferenceEquals(instance, null))
                    {
                        throw new global::System.NotSupportedException("The builder requires an existing instance because this property cannot be initialized automatically.");
                    }

                    instance = builder(instance);

                    return subject.WithDependency(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Classes.Testing.SkipAutoInitializationOnType WithDependency(this global::Fluentify.Classes.Testing.SkipAutoInitializationOnType subject, global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent value)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    global::Fluentify.Internal.Extensions.ThrowIfNull(value, "value");

                    return new global::Fluentify.Classes.Testing.SkipAutoInitializationOnType
                    {
                        Age = subject.Age,
                        Dependency = value,
                    };
                }
            }
        }
        """;

    private const string SkipAutoInitializationOnTypeWithExtensionsContent = """
        namespace Fluentify.Classes.Testing
        {
            public static partial class SkipAutoInitializationOnTypeExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                internal static global::Fluentify.Classes.Testing.SkipAutoInitializationOnType With(this global::Fluentify.Classes.Testing.SkipAutoInitializationOnType subject, global::System.Func<int> age = default, global::System.Func<global::Fluentify.Classes.Testing.SkipAutoInitializationOnType.Dependent> dependency = default)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    var ageValue = global::System.Object.ReferenceEquals(age, null) ? subject.Age : age();
                    var dependencyValue = global::System.Object.ReferenceEquals(dependency, null) ? subject.Dependency : dependency();

                    global::Fluentify.Internal.Extensions.ThrowIfNull(dependencyValue, "dependency");

                    return new global::Fluentify.Classes.Testing.SkipAutoInitializationOnType
                    {
                        Age = ageValue,
                        Dependency = dependencyValue,
                    };
                }
            }
        }
        """;
}