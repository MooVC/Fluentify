namespace Fluentify.Syntax.TypeDeclarationSyntaxExtensionsTests;

using Fluentify.Model;
using Fluentify.Semantics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Fluentify.Syntax.TypeDeclarationSyntaxExtensions_Resources;

public sealed class WhenToSubjectIsCalled
{
    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenABooleanTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.Boolean, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.Boolean, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenACrossReferencedTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.CrossReferenced, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.CrossReferenced, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial)> GivenAGlobalTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.Global, false),
            (Records.Instance.Compilation, Records.Instance.Global, true),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenAMultipleGenericTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.MultipleGenerics, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.MultipleGenerics, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenANestedTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.NestedInClass, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.NestedInClass, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenASimpleTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.Simple, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.Simple, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition, bool IsPartial, string Type)> GivenASingleGenericTypeThenTheExpectedSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.SingleGeneric, false, nameof(Classes)),
            (Records.Instance.Compilation, Records.Instance.SingleGeneric, true, nameof(Records)),
        ];
    }

    public static IEnumerable<(Compilation Compilation, Definition Definition)> GivenUnannotatedOrUnsupportedThenNoSubjectIsReturnedData()
    {
        return
        [
            (Classes.Instance.Compilation, Classes.Instance.Unannotated),
            (Records.Instance.Compilation, Records.Instance.Unannotated),
            (Classes.Instance.Compilation, Classes.Instance.Unsupported),
            (Records.Instance.Compilation, Records.Instance.Unsupported),
        ];
    }

    [Test]
    public void GivenNullCompilationThenArgumentNullExceptionIsThrown()
    {
        // Arrange & Act
        Action act = () => TypeDeclarationSyntaxExtensions.ToSubject(default, default!, false, CancellationToken.None);

        // Assert
        ArgumentNullException exception = act.ShouldThrow<ArgumentNullException>();
        exception.ParamName.ShouldBe("compilation");
        exception.Message.ShouldStartWith(ToSubjectCompilationRequired);
    }

    [Test]
    [MethodDataSource(nameof(GivenABooleanTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenABooleanTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(int)", "default(bool)", "default(string)"] : [],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "Boolean",
            Namespace = $"Fluentify.{type}.Testing",
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new int()",
                            IsFrameworkType = true,
                            Name = "int",
                        },
                    },
                    Name = "Age",
                },
                new Property
                {
                    Descriptor = "IsRetired",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new bool()",
                            IsFrameworkType = true,
                            Name = "bool",
                        },
                    },
                    Name = "IsRetired",
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Name",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.Boolean",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenACrossReferencedTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenACrossReferencedTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(string)", "default(global::Fluentify.Records.Testing.Simple)"] : [],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "CrossReferenced",
            Namespace = $"Fluentify.{type}.Testing",
            Properties =
            [
                new Property
                {
                    Descriptor = "WithDescription",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Description",
                },
                new Property
                {
                    Descriptor = "WithSimple",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = $"new global::Fluentify.{type}.Testing.Simple()",
                            IsBuildable = true,
                            Name = $"global::Fluentify.{type}.Testing.Simple",
                        },
                    },
                    Name = "Simple",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.CrossReferenced",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenAGlobalTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenAGlobalTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial)
    {
        // Arrange
        string annotation = isPartial
            ? "?"
            : string.Empty;

        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(int)", "default(string)", "default(IReadOnlyList<object>?)"] : [],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "Global",
            Namespace = string.Empty,
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new int()",
                            IsFrameworkType = true,
                            Name = "int",
                        },
                    },
                    Name = "Age",
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Name",
                },
                new Property
                {
                    Descriptor = "WithAttributes",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new IReadOnlyList<object>()",
                            IsNullable = isPartial,
                            Name = $"IReadOnlyList<object>{annotation}",
                        },
                    },
                    Name = "Attributes",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = "global::Global",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenAMultipleGenericTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenAMultipleGenericTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        string annotation = isPartial
            ? "?"
            : string.Empty;

        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(T1?)", "default(T2?)", "default(T3)"] : [],
            Generics =
            [
                new Generic
                {
                    Constraints = ["struct"],
                    Name = "T1",
                },
                new Generic
                {
                    Constraints = ["class", "new()"],
                    Name = "T2",
                },
                new Generic
                {
                    Constraints = ["IEnumerable<string>"],
                    Name = "T3",
                },
            ],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "MultipleGenerics",
            Namespace = $"Fluentify.{type}.Testing",
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Name = "Age",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = $"new T1()",
                            IsNullable = isPartial,
                            IsValueType = true,
                            Name = $"T1{annotation}",
                        },
                    },
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = $"new T2()",
                            IsBuildable = true,
                            IsNullable = isPartial,
                            Name = "T2",
                        },
                    },
                    Name = "Name",
                },
                new Property
                {
                    Descriptor = "WithAttributes",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new T3()",
                            Name = "T3",
                        },
                    },
                    Name = "Attributes",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.MultipleGenerics<T1, T2, T3>",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenANestedTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenANestedTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        string annotation = isPartial
            ? "?"
            : string.Empty;

        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(int)", "default(string)", "default(IReadOnlyList<object>?)"] : [],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "NestedInClass",
            Namespace = $"Fluentify.{type}.Testing",
            Nesting = [new Nesting { Declaration = "partial class", Name = "Outter", Qualification = "Outter" }],
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new int()",
                            IsFrameworkType = true,
                            Name = "int",
                        },
                    },
                    Name = "Age",
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Name",
                },
                new Property
                {
                    Descriptor = "WithAttributes",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new IReadOnlyList<object>()",
                            IsNullable = isPartial,
                            Name = $"IReadOnlyList<object>{annotation}",
                        },
                    },
                    Name = "Attributes",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.Outter.NestedInClass",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenASimpleTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenASimpleTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        string annotation = isPartial
            ? "?"
            : string.Empty;

        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(int)", "default(string)", "default(IReadOnlyList<object>?)"] : [],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "Simple",
            Namespace = $"Fluentify.{type}.Testing",
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new int()",
                            IsFrameworkType = true,
                            Name = "int",
                        },
                    },
                    Name = "Age",
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Name",
                },
                new Property
                {
                    Descriptor = "WithAttributes",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new IReadOnlyList<object>()",
                            IsNullable = isPartial,
                            Name = $"IReadOnlyList<object>{annotation}",
                        },
                    },
                    Name = "Attributes",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.Simple",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    [MethodDataSource(nameof(GivenASingleGenericTypeThenTheExpectedSubjectIsReturnedData))]
    public void GivenASingleGenericTypeThenTheExpectedSubjectIsReturned(Compilation compilation, Definition definition, bool isPartial, string type)
    {
        // Arrange
        var expected = new Subject
        {
            Accessibility = Accessibility.Public,
            ConstructorArguments = definition.Syntax is RecordDeclarationSyntax ? ["default(int)", "default(string)", "default(T?)"] : [],
            Generics =
            [
                new Generic
                {
                    Constraints = ["IEnumerable"],
                    Name = "T",
                },
            ],
            IsPartial = isPartial,
            IsRecord = definition.Syntax is RecordDeclarationSyntax,
            Name = "SingleGeneric",
            Namespace = $"Fluentify.{type}.Testing",
            Properties =
            [
                new Property
                {
                    Descriptor = "WithAge",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new int()",
                            IsFrameworkType = true,
                            Name = "int",
                        },
                    },
                    Name = "Age",
                },
                new Property
                {
                    Descriptor = "WithName",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new string()",
                            IsFrameworkType = true,
                            Name = "string",
                        },
                    },
                    Name = "Name",
                },
                new Property
                {
                    Descriptor = "WithAttributes",
                    Kind = new()
                    {
                        Type = new()
                        {
                            Initialization = "new T()",
                            IsNullable = isPartial,
                            Name = "T",
                        },
                    },
                    Name = "Attributes",
                },
            ],
            SupportsNullableReferenceTypes = true,
            Type = new()
            {
                IsBuildable = !isPartial,
                Name = $"global::Fluentify.{type}.Testing.SingleGeneric<T>",
            },
        };

        // Act
        var actual = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        ClearThrowsWhenValueIsNull(actual);
        actual.ShouldBe(expected);
    }

    [Test]
    public void GivenNullSyntaxThenNoSubjectIsReturned()
    {
        // Arrange
        TypeDeclarationSyntax? syntax = default;

        // Act
        var subject = syntax.ToSubject(Classes.Instance.Compilation, true, CancellationToken.None);

        // Assert
        subject.ShouldBeNull();
    }

    [Test]
    [MethodDataSource(nameof(GivenUnannotatedOrUnsupportedThenNoSubjectIsReturnedData))]
    public void GivenUnannotatedOrUnsupportedThenNoSubjectIsReturned(Compilation compilation, Definition definition)
    {
        // Act
        var subject = definition.Syntax.ToSubject(compilation, true, CancellationToken.None);

        // Assert
        subject.ShouldBeNull();
    }

    private static void ClearThrowsWhenValueIsNull(Subject? subject)
    {
        if (subject is null)
        {
            return;
        }

        foreach (Property property in subject.Properties)
        {
            property.ThrowsWhenValueIsNull = false;
        }
    }
}