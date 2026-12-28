namespace Fluentify.Snippets;

public static partial class Records
{
    public const string DescriptorOnRequiredContent = """
        namespace Fluentify.Records.Testing
        {
            using System.Collections.Generic;

            [Fluentify]
            public sealed partial record DescriptorOnRequired([Descriptor("Aged")] int Age, string Name, IReadOnlyList<object>? Attributes = default);
        }
        """;

    public static readonly Declared DescriptorOnRequired;

    public static readonly Generated DescriptorOnRequiredConstructor = new(
        DescriptorOnRequiredConstructorContent,
        typeof(RecordGenerator),
        "Fluentify.Records.Testing.DescriptorOnRequired.ctor");

    public static readonly Generated DescriptorOnRequiredAgedExtensions = new(
        DescriptorOnRequiredAgedExtensionsContent,
        typeof(RecordGenerator),
        "Fluentify.Records.Testing.DescriptorOnRequiredExtensions.Aged");

    public static readonly Generated DescriptorOnRequiredWithAttributesExtensions = new(
        DescriptorOnRequiredWithAttributesExtensionsContent,
        typeof(RecordGenerator),
        "Fluentify.Records.Testing.DescriptorOnRequiredExtensions.WithAttributes");

    public static readonly Generated DescriptorOnRequiredWithNameExtensions = new(
        DescriptorOnRequiredWithNameExtensionsContent,
        typeof(RecordGenerator),
        "Fluentify.Records.Testing.DescriptorOnRequiredExtensions.WithName");

    private const string DescriptorOnRequiredConstructorContent = """
        #nullable enable
        #pragma warning disable CS8625

        namespace Fluentify.Records.Testing
        {
            partial record DescriptorOnRequired
            {
                #pragma warning disable CS8604

                #if NET7_0_OR_GREATER
                [global::System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute]
                #endif
                public DescriptorOnRequired()
                    : this(default(int), default(string), default(global::System.Collections.Generic.IReadOnlyList<object>?))
                {
                }

                #pragma warning restore CS8604
            }
        }

        #pragma warning restore CS8625
        #nullable restore
        """;

    private const string DescriptorOnRequiredAgedExtensionsContent = """
        #nullable enable
        #pragma warning disable CS8625

        namespace Fluentify.Records.Testing
        {
            public static partial class DescriptorOnRequiredExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired Aged(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, int value)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    return subject with
                    {
                        Age = value,
                    };
                }
            }
        }

        #pragma warning restore CS8625
        #nullable restore
        """;

    private const string DescriptorOnRequiredWithAttributesExtensionsContent = """
        #nullable enable
        #pragma warning disable CS8625

        namespace Fluentify.Records.Testing
        {
            public static partial class DescriptorOnRequiredExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired WithAttributes(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, global::System.Func<object, object> builder, params object[] values)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(values, "values");

                    foreach (var value in values)
                    {
                        subject = subject.WithAttributes(value, builder);
                    }

                    return subject;
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired WithAttributes(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, object instance, global::System.Func<object, object> builder)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    instance = builder(instance);

                    return subject.WithAttributes(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired WithAttributes(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, global::System.Func<object, object> builder)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(builder, "builder");

                    var instance = new object();

                    instance = builder(instance);

                    return subject.WithAttributes(instance);
                }

                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired WithAttributes(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, params object[] values)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");
                    global::Fluentify.Internal.Extensions.ThrowIfNull(values, "values");

                    global::System.Collections.Generic.IReadOnlyList<object>? value = values;

                    if (subject.Attributes != null)
                    {
                        value = global::System.Linq.Enumerable.ToArray(global::System.Linq.Enumerable.Concat(subject.Attributes, values));
                    }

                    return subject with
                    {
                        Attributes = value,
                    };
                }
            }
        }

        #pragma warning restore CS8625
        #nullable restore
        """;

    private const string DescriptorOnRequiredWithNameExtensionsContent = """
        #nullable enable
        #pragma warning disable CS8625

        namespace Fluentify.Records.Testing
        {
            public static partial class DescriptorOnRequiredExtensions
            {
                [global::Fluentify.Internal.FluentUpdateAttribute]
                public static global::Fluentify.Records.Testing.DescriptorOnRequired WithName(this global::Fluentify.Records.Testing.DescriptorOnRequired subject, string value)
                {
                    global::Fluentify.Internal.Extensions.ThrowIfNull(subject, "subject");

                    global::Fluentify.Internal.Extensions.ThrowIfNull(value, "value");

                    return subject with
                    {
                        Name = value,
                    };
                }
            }
        }

        #pragma warning restore CS8625
        #nullable restore
        """;
}