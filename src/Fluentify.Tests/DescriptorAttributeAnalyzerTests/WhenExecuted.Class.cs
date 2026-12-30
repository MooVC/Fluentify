namespace Fluentify.DescriptorAttributeAnalyzerTests;

using Fluentify.Snippets;
using Microsoft.CodeAnalysis.Text;

public partial class WhenExecuted
{
    public sealed class Class
        : WhenExecuted
    {
        public Class()
            : base(Classes.ReferenceAssemblies, Classes.LanguageVersion)
        {
        }

        [Test]
        [Arguments("Clear = \"ClearLines\"")]
        [Arguments("Replace = \"ReplaceLines\"")]
        [Arguments("\"WithLines\", Clear = \"ClearLines\"")]
        [Arguments("\"Including\", Replace = \"ReplaceLines\", Clear = \"ClearLines\"")]
        public async Task GivenACollectionDescriptorThenNoRedundantOrInvalidNameDiagnosticIsRaised(string arguments)
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [Descriptor({{arguments}})]
                    public int[] Lines { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenANamedClearOptionThenTheDefaultAppendNameIsCheckedForDuplicates()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedDuplicateDescriptorRule("WithLines", "Other", "Lines", "Order", new LinePosition(8, 5)));

            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [Descriptor(Clear = "ClearLines")]
                    public int[] Lines { get; set; }

                    [Descriptor("WithLines")]
                    public int[] Other { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("\"Pie\", Replace = \"Pie\"")]
        [Arguments("\"Pie\", Clear = \"Pie\"")]
        [Arguments("Clear = \"Pie\", Replace = \"Pie\"")]
        [Arguments("Replace = \"Pie\", Clear = \"Pie\"")]
        [Arguments("\"Pie\", Clear = \"Pie\", Replace = \"Pie\"")]
        [Arguments("\"Pie\", Replace = \"Pie\", Clear = \"Pie\"")]
        public async Task GivenOverlappingCollectionNamesThenOneConflictIsReportedOnTheDescriptor(string arguments)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Lines", "Pie"));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [{|#0:Descriptor({{arguments}})|}]
                    public int[] Lines { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAnInvalidInheritedDescriptorThenTheSameDeclarationIsReportedOnlyOnce()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Lines", "Pie"));

            TestCode = """
                using Fluentify;

                [Fluentify]
                public class Order
                {
                    [{|#0:Descriptor("Pie", Replace = "Pie", Clear = "Pie")|}]
                    public int[] Lines { get; set; }
                }

                [Fluentify]
                public sealed class SpecialOrder : Order
                {
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAnInheritedDescriptorWhenADerivedPartialTypeAddsAConflictThenTheConflictIsReported()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Lines", "Reset"));

            TestCode = """
                using Fluentify;

                public class Order
                {
                    [{|#0:Descriptor(Clear = "Reset")|}]
                    public int[] Lines { get; set; }
                }

                [Fluentify]
                public sealed partial class SpecialOrder : Order
                {
                }

                public partial class SpecialOrder
                {
                    [Descriptor("Reset")]
                    public int[] Extras { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Clear", "WithOther", true)]
        [Arguments("Clear", "WithOther", false)]
        [Arguments("Replace", "WithOther", true)]
        [Arguments("Replace", "WithOther", false)]
        [Arguments("Clear", "Reset", true)]
        [Arguments("Clear", "Reset", false)]
        [Arguments("Replace", "Reset", true)]
        [Arguments("Replace", "Reset", false)]
        public async Task GivenAnotherPropertyUsesTheNameThenTheCollectionOptionIsReportedRegardlessOfOrder(
            string operation,
            string name,
            bool collectionFirst)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Lines", name));
            string collection = $$"""[{|#0:Descriptor({{operation}} = "{{name}}")|}] public int[] Lines { get; set; }""";
            string other = name == "Reset"
                ? """[Descriptor("Reset")] public int[] Other { get; set; }"""
                : "public int[] Other { get; set; }";

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    {{(collectionFirst ? collection : other)}}
                    {{(collectionFirst ? other : collection)}}
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Clear", "Clear")]
        [Arguments("Clear", "Replace")]
        [Arguments("Replace", "Clear")]
        [Arguments("Replace", "Replace")]
        public async Task GivenTwoCollectionsReuseAnOperationNameThenOnlyTheSecondDescriptorIsReported(string first, string second)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Second", "Reset"));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [Descriptor({{first}} = "Reset")]
                    public int[] First { get; set; }

                    [{|#0:Descriptor({{second}} = "Reset")|}]
                    public int[] Second { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Clear", "With", "public int Value { get; set; }")]
        [Arguments("Replace", "OrderExtensions", "public int Value { get; set; }")]
        [Arguments("Clear", "Reset", "public void Reset() { }")]
        [Arguments("Replace", "Reset", "public void Reset(params int[] items) { }")]
        [Arguments("Clear", "Reset", "[Descriptor(\"Scored\"), Shortcut(\"Reset\")] public int? Score { get; set; }")]
        [Arguments("Replace", "Reset", "[Descriptor(\"Scored\"), Shortcut(\"Reset\")] public int? Score { get; set; }")]
        [Arguments("Clear", "Reset", "[Shortcut(\"Reset\", 0)] public int Value { get; set; }")]
        [Arguments("Replace", "Reset", "[Shortcut(\"Reset\", 0)] public int Value { get; set; }")]
        public async Task GivenAReservedOrCallableNameThenTheCollectionDescriptorIsReported(string operation, string name, string member)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedCollectionConflict("Lines", name));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [{|#0:Descriptor({{operation}} = "{{name}}")|}]
                    public int[] Lines { get; set; }

                    {{member}}
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Clear", "null")]
        [Arguments("Replace", "null")]
        [Arguments("Clear", "\"\"")]
        [Arguments("Replace", "\"   \"")]
        [Arguments("Clear", "\"clearLines\"")]
        [Arguments("Replace", "\"Replace_Lines\"")]
        public async Task GivenAnInvalidCollectionNameThenTheDiagnosticIdentifiesTheOperation(string operation, string value)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedInvalidCollectionDescriptorRule(
                "Lines",
                $"Give {operation} a method name that starts with an uppercase letter and contains only letters and digits"));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [{|#0:Descriptor({{operation}} = {{value}})|}]
                    public int[] Lines { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("int Lines { get; set; }")]
        [Arguments("int? Lines { get; set; }")]
        [Arguments("int[] Lines { get; }")]
        [Arguments("int[] Lines { get; private set; }")]
        public async Task GivenAnUnsupportedPropertyThenTheDiagnosticRequiresAWritableCollection(string property)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedInvalidCollectionDescriptorRule(
                "Lines",
                "Use Replace and Clear on a writable collection that supports appending elements"));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [{|#0:Descriptor(Clear = "ClearLines")|}]
                    public {{property}}
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAFactoryOnlyCollectionThenTheDiagnosticRequiresAConstructor()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedInvalidCollectionDescriptorRule(
                "Lines",
                "Replace and Clear require an accessible parameterless constructor for a concrete mutable collection"));

            TestCode = """
                using System.Collections.Generic;
                using Fluentify;

                [AutoInitializeWith(nameof(Shared))]
                public sealed class Lines : List<int>
                {
                    private Lines() { }

                    public static Lines Shared { get; } = new Lines { 1 };
                }

                [Fluentify]
                public sealed class Order
                {
                    [{|#0:Descriptor(Replace = "ReplaceLines")|}]
                    public Lines Lines { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAnIgnoredCollectionThenTheOptionsAreDisregardedWithoutReservingNames()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedDisregardedRule("History", new LinePosition(5, 5)));

            TestCode = """
                using Fluentify;

                [Fluentify]
                public sealed class Order
                {
                    [Descriptor(Clear = "Reset", Replace = "Reset"), Ignore]
                    public int[] History { get; set; }

                    [Descriptor(Replace = "Reset")]
                    public int[] Lines { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Valid")]
        [Arguments("inValid")]
        public async Task GivenADescriptorOnASealedClassWhenFluentifyIsNotAppliedThenMissingFluentifyRuleIsRaised(string descriptor)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedMissingFluentifyRule("Property", "TestClass", new LinePosition(4, 5)));

            TestCode = $$"""
                using Fluentify;

                public sealed class TestClass
                {
                    [Descriptor("{{descriptor}}")]
                    public string Property { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Valid")]
        public async Task GivenADescriptorOnANonSealedClassWhenFluentifyIsNotAppliedThenNoDiagnosticIsRaised(string descriptor)
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                public class TestClass
                {
                    [Descriptor("{{descriptor}}")]
                    public string Property { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenADuplicateDescriptorWhenFluentifyIsAppliedToTheClassThenDuplicateDescriptorRuleIsRaised()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedDuplicateDescriptorRule("Update", "SecondProperty", "FirstProperty", "TestClass", new LinePosition(8, 5)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("Update")]
                    public string FirstProperty { get; set; }

                    [Descriptor("Update")]
                    public string SecondProperty { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAPropertySharingADescriptorWithAnIgnoredPropertyWhenFluentifyIsAppliedToTheClassThenNoDuplicateDescriptorRuleIsRaised()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedDisregardedRule("FirstProperty", new LinePosition(5, 5)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("Update")]
                    [Ignore]
                    public string FirstProperty { get; set; }

                    [Descriptor("Update")]
                    public string SecondProperty { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenARedundantSelfDescriptorOnANonBooleanWhenFluentifyIsAppliedToTheClassThenDisregardedRuleIsRaised()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedRedundantRule("WithName", "Name", new LinePosition(5, 5)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("WithName")]
                    public string Name { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenASelfDescriptorOnABooleanWhenFluentifyIsAppliedToTheClassThenDisregardedRuleIsRaised()
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedRedundantRule("IsActive", "IsActive", new LinePosition(5, 5)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor]
                    public bool IsActive { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenASelfDescriptorOnANonBooleanWhenFluentifyIsAppliedToTheClassThenThenNoDiagnosticIsRaised()
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor]
                    public string Name { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        public async Task GivenAValidDescriptorOnABooleanWhenFluentifyIsAppliedToTheClassThenNoDiagnosticIsRaised()
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("IsDifferent")]
                    public bool IsActive { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("CalculateTotalPrice")]
        [Arguments("GenerateReport")]
        [Arguments("SendEmailNotification")]
        [Arguments("ValidateUserCredentials")]
        [Arguments("ParseJsonResponse")]
        [Arguments("UpdateDatabaseRecord")]
        [Arguments("ConvertCurrency")]
        [Arguments("FetchWeatherData")]
        [Arguments("ResizeImage")]
        [Arguments("ProcessOrder")]
        public async Task GivenAValidDescriptorOnAnIgnoredPropertyWhenFluentifyIsAppliedToTheClassThenDisregardedRuleIsRaised(string descriptor)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedDisregardedRule("IgnoredPropertyWithValidDiscriptor", new LinePosition(5, 5)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("{{descriptor}}")]
                    [Ignore]
                    public string IgnoredPropertyWithValidDiscriptor { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("CalculateTotalPrice")]
        [Arguments("GenerateReport")]
        [Arguments("SendEmailNotification")]
        [Arguments("ValidateUserCredentials")]
        [Arguments("ParseJsonResponse")]
        [Arguments("UpdateDatabaseRecord")]
        [Arguments("ConvertCurrency")]
        [Arguments("FetchWeatherData")]
        [Arguments("ResizeImage")]
        [Arguments("ProcessOrder")]
        public async Task GivenAValidDescriptorWhenFluentifyIsAppliedToTheClassThenNoDiagnosticIsRaised(string descriptor)
        {
            // Arrange
            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("{{descriptor}}")]
                    public string Property { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }

        [Test]
        [Arguments("Calculate-Total-Price")]
        [Arguments("123GenerateReport")]
        [Arguments("Send Email Notification")]
        [Arguments("ValidateUser$Credentials")]
        [Arguments("ParseJson.Response")]
        [Arguments("Update Database Record")]
        [Arguments("convertCurrency")]
        [Arguments("Fetch_Weather_Data")]
        [Arguments("Resize Image")]
        [Arguments("Process@Order")]
        public async Task GivenAnInvalidDescriptorWhenFluentifyIsAppliedToTheClassThenTheValidNamingRuleDiagnosticIsRaised(string descriptor)
        {
            // Arrange
            ExpectedDiagnostics.Add(GetExpectedValidNamingRule(descriptor, new LinePosition(5, 16)));

            TestCode = $$"""
                using Fluentify;

                [Fluentify]
                public class TestClass
                {
                    [Descriptor("{{descriptor}}")]
                    public string Property { get; set; }
                }
                """;

            // Act & Assert
            await ActAndAssertAsync();
        }
    }
}