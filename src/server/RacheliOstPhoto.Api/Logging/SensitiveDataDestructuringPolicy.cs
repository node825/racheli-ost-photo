using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Serilog.Core;
using Serilog.Events;

namespace RacheliOstPhoto.Api.Logging;

/// <summary>
/// When an object is logged with destructuring (<c>{@Request}</c>), properties that hold personal data or secrets
/// are replaced by <c>***</c>. Spec section 11: Password, tokens, Phone, Email and FullName never reach the log.
/// </summary>
public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private const string Mask = "***";

    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password",
        "PasswordHash",
        "Secret",
        "Token",
        "AccessToken",
        "RefreshToken",
        "Phone",
        "WhatsAppNumber",
        "Email",
        "FullName",
    };

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);

        var type = value.GetType();

        // Leave scalars, strings, enums and framework types to Serilog's own handling.
        if (type.IsPrimitive || type.IsEnum || value is string || type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true)
        {
            result = null;
            return false;
        }

        var properties = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .Select(property => new LogEventProperty(
                property.Name,
                SensitiveNames.Contains(property.Name)
                    ? new ScalarValue(Mask)
                    : propertyValueFactory.CreatePropertyValue(property.GetValue(value), destructureObjects: true)));

        result = new StructureValue(properties, type.Name);
        return true;
    }
}
