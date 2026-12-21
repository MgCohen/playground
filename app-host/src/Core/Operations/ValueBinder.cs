namespace AppHosting;

using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

// The one binder: text values (command line, query) and JSON values (body, pipe, MCP) to typed values.
public static class ValueBinder {
    public static Result<object?> Bind(OperationParameter parameter, IReadOnlyDictionary<string, string?> values, object? defaultValue = null) {
        var found = values.FirstOrDefault(v => string.Equals(v.Key, parameter.Name, StringComparison.OrdinalIgnoreCase));
        if (found.Key is null) {
            if (parameter.Required) {
                return Errors.Of(Errors.NotValid, $"The operation needs the value '{parameter.Name}'.");
            }
            return defaultValue;
        }
        if (found.Value is null) {
            if (parameter.Type.IsValueType && Nullable.GetUnderlyingType(parameter.Type) is null) {
                return Errors.Of(Errors.NotValid, $"The value '{parameter.Name}' must not be null.");
            }
            return default(Result<object?>);
        }
        try {
            return Convert(parameter.Type, found.Value);
        } catch (Exception e) when (e is FormatException or ArgumentException or NotSupportedException or OverflowException or JsonException
            || e.InnerException is FormatException or OverflowException) {
            return Errors.Of(Errors.NotValid, $"The value '{parameter.Name}' is not valid: {e.Message}");
        }
    }

    public static object? Convert(Type type, string text) {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (target == typeof(string)) {
            return text;
        }
        if (target.IsEnum) {
            return Enum.Parse(target, text, ignoreCase: true);
        }
        if (target == typeof(DateTime)) {
            return DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }
        var converter = TypeDescriptor.GetConverter(target);
        if (converter.CanConvertFrom(typeof(string)) && target != typeof(object)) {
            return converter.ConvertFromInvariantString(text);
        }
        return JsonSerializer.Deserialize(text, target, JsonSerializerOptions.Web);
    }

    public static bool IsSimple(Type type) {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        return target.IsPrimitive || target.IsEnum || target == typeof(string) || target == typeof(decimal)
            || target == typeof(DateTime) || target == typeof(DateTimeOffset) || target == typeof(Guid) || target == typeof(TimeSpan);
    }
}
