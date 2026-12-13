using System.Globalization;
using System.Text.Json;

namespace ModulesApp.Helpers;

public class DataConvertor
{
    public static List<T?> ToList<T>(object? value)
    {
        var targetType = typeof(T);

        if (value is JsonElement json && json.ValueKind == JsonValueKind.Array)
        {
            var result = new List<T?>(json.GetArrayLength());

            foreach (var element in json.EnumerateArray())
            {
                result.Add(ConvertElement<T>(element, targetType));
            }
            return result;
        }

        if (value is System.Collections.IEnumerable enumerable && value is not string)
        {
            var result = new List<T?>();
                
            foreach (var element in enumerable)
            {
                if (element is JsonElement jsonElem)
                {
                    result.Add(ConvertElement<T>(jsonElem, targetType));
                }
                else
                {
                    result.Add(ConvertPlain<T>(element, targetType));
                }
            }
            return result;
        }

        return [];
    }

    private static T? ConvertElement<T>(JsonElement element, Type targetType)
    {
        if (element.ValueKind == JsonValueKind.Null)
            return default;
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        object? converted = underlyingType switch
        {
            var t when t == typeof(string) => ToString(element),
            var t when t == typeof(double) => ToDouble(element),
            var t when t == typeof(bool) => ToBool(element),
            var t when t == typeof(int) => ToInt32(element),
            var t when t == typeof(long) => ToInt64(element),
            var t when t == typeof(decimal) => ToDecimal(element),
            var t when t == typeof(DateTime) => ToDateTime(element),
            _ => null
        };

        return (T?)converted;
    }

    private static T? ConvertPlain<T>(object? element, Type targetType)
    {
        if (element == null)
        {
            return default;
        }
        try
        {
            if (targetType.IsAssignableFrom(element.GetType()))
            {
                return (T)element;
            }
            var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            return (T)Convert.ChangeType(element, underlyingType);
        }
        catch
        {
            return default;
        }
    }


    public static string ToString(object? value)
    {
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.String)
            {
                return json.GetString() ?? string.Empty;
            }
            return json.ToString();
        }

        if (value is System.Collections.IEnumerable enumerable && value is not string)
        {
            var items = new List<string>();
            foreach (var item in enumerable)
            {
                items.Add(ToString(item));
            }
            return "[" + string.Join(", ", items) + "]";
        }

        return value?.ToString() ?? string.Empty;
    }

    public static double ToDouble(object? value)
    {
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.Number)
            {
                return json.GetDouble();
            }
            else if (json.ValueKind == JsonValueKind.String && double.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
        }
        if (value is string str && double.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        return default;
    }

    // only real numbers, strings and booleans are not accepted
    public static bool TryToNumber(object? value, out double result)
    {
        result = value switch
        {
            JsonElement { ValueKind: JsonValueKind.Number } json => json.GetDouble(),
            double d => d,
            // through text, a direct cast would turn 25.3f into 25.299999237060547
            float f => double.Parse(f.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
            decimal m => (double)m,
            int i => i,
            long l => l,
            short s => s,
            ushort us => us,
            uint ui => ui,
            ulong ul => ul,
            byte b => b,
            sbyte sb => sb,
            _ => double.NaN
        };
        return double.IsFinite(result);
    }

    public static int ToInt32(object? value)
    {
        if (value is int intValue)
        {
            return intValue;
        }
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.Number)
            {
                return json.GetInt32();
            }
            else if (json.ValueKind == JsonValueKind.String && int.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
        }
        if (value is string str && int.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        return default;
    }

    public static decimal ToDecimal(object? value)
    {
        if (value is decimal decimalValue)
        {
            return decimalValue;
        }
        if (value is int intValue)
        {
            return (decimal)intValue;
        }
        if (value is double doubleValue)
        {
            return (decimal)doubleValue;
        }
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.Number)
            {
                return json.GetDecimal();
            }
            else if (json.ValueKind == JsonValueKind.String && decimal.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
        }
        if (value is string str && decimal.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        return default;
    }

    public static long ToInt64(object? value)
    {
        if (value is long longValue)
        {
            return longValue;
        }
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.Number)
            {
                return json.GetInt64();
            }
            else if (json.ValueKind == JsonValueKind.String && long.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
        }
        if (value is string str && long.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        return default;
    }

    public static DateTime ToDateTime(object? value)
    {
        if (value is DateTime dateTimeValue)
        {
            return dateTimeValue;
        }
        if (value is JsonElement json)
        {
            if (json.ValueKind == JsonValueKind.String && DateTime.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
            else if (json.ValueKind == JsonValueKind.Number && DateTime.TryParse(json.GetDouble().ToString(), out parsed))
            {
                return parsed;
            }
        }
        if (value is string str && DateTime.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        return default;
    }

    public static bool ToBool(object? value)
    {
        if (value is bool boolValue)
        {
            return boolValue;
        }
        if (value is JsonElement json)
        {
            if(json.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            else if (json.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            else if (json.ValueKind == JsonValueKind.String && bool.TryParse(json.GetString(), out var parsed))
            {
                return parsed;
            }
            else if (json.ValueKind == JsonValueKind.Number)
            {
                if (json.GetDouble() == 0)
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }
        if (value is string str && bool.TryParse(str, out var parsedValue))
        {
            return parsedValue;
        }
        if (value is double i)
        {
            return i != 0;
        }
        return false;
    }

    public static double[] ToDoubleArray(object? value)
    {
        if (value is JsonElement json && json.ValueKind == JsonValueKind.Array)
        {
            try
            {
                return json.EnumerateArray().Select(e => e.GetDouble()).ToArray();
            }
            catch
            {
                return [];
            }
        }

        if (value is double[] array)
        {
            return array;
        }

        if (value is List<double> list)
        {
            return list.ToArray();
        }

        if (value is IEnumerable<double> enumerable)
        {
            return enumerable.ToArray();
        }

        return [];
    }


    //public static JsonElement ToJsonArray(object? value)
    //{
    //    if (value is JsonElement json)
    //    {
    //        if (json.ValueKind == JsonValueKind.Array)
    //        {
    //            return json;
    //        }
    //        else
    //        {
    //            return JsonSerializer.SerializeToElement(new List<object?> { value });
    //        }
    //    }
    //    if (value is List<object?> list)
    //    { 
    //        return JsonSerializer.SerializeToElement(list);
    //    }
    //    return JsonSerializer.SerializeToElement(new List<object?> { value });
    //}
}
