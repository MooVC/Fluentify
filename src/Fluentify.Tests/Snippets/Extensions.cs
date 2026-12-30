namespace Fluentify.Snippets;

public static class Extensions
{
    public static readonly Generated Internal = new(
        """
            namespace Fluentify.Internal
            {
                internal static class Extensions
                {
                    public static void ThrowIfNull<T>(this T subject, string paramName)
                    {
                        if (subject == null)
                        {
                            throw new global::System.ArgumentNullException(paramName, "A non-null argument is required.");
                        }
                    }
                }

                [global::System.AttributeUsageAttribute(global::System.AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
                internal sealed class FluentUpdateAttribute
                    : global::System.Attribute
                {
                    public string PositionalParameters { get; set; }
                }
            }
            """,
        typeof(InternalExtensionsGenerator),
        "Fluentify.Internal.Extensions");
}