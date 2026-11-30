using System.Text.Json;

namespace RightRule_CodeGen;

internal static class JsonHelpers
{
    public static JsonElement? Find(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        foreach (var property in element.EnumerateObject())
            if (names.Any(name => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))) return property.Value;
        return null;
    }

    public static string? String(JsonElement element, params string[] names)
    {
        var value = Find(element, names);
        return value is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;
    }

    public static IEnumerable<JsonElement> Collection(JsonElement root, params string[] names)
    {
        var direct = Find(root, names);
        if (direct is { ValueKind: JsonValueKind.Array } array) return array.EnumerateArray().ToArray();
        if (root.ValueKind == JsonValueKind.Array) return root.EnumerateArray().ToArray();
        return [];
    }

    public static string Identifier(string value)
    {
        var chars = value.Select((c, i) => char.IsAsciiLetter(c) || c == '_' || (i > 0 && char.IsAsciiDigit(c)) ? c : '_').ToArray();
        var result = new string(chars);
        if (result.Length == 0 || char.IsDigit(result[0])) result = "_" + result;
        if (Keywords.Contains(result)) result = "@" + result;
        return result;
    }

    public static string UniqueIdentifier(string value, ISet<string> usedNames)
    {
        ArgumentNullException.ThrowIfNull(usedNames);
        var baseName = Identifier(value);
        if (baseName.StartsWith('@')) baseName = baseName[1..];
        var candidate = baseName;
        var suffix = 2;
        while (!usedNames.Add(candidate)) candidate = $"{baseName}{suffix++}";
        return Identifier(candidate);
    }

    public static string StringContent(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString() ?? "",
        JsonValueKind.Null => "",
        _ => value.GetRawText()
    };

    public static string Literal(string? value)
    {
        var text = value ?? "";
        var result = new System.Text.StringBuilder(text.Length + 2);
        result.Append('"');

        foreach (var character in text)
        {
            switch (character)
            {
                case '"': result.Append("\\\""); break;
                case '\\': result.Append("\\\\"); break;
                case '\0': result.Append("\\0"); break;
                case '\a': result.Append("\\a"); break;
                case '\b': result.Append("\\b"); break;
                case '\f': result.Append("\\f"); break;
                case '\n': result.Append("\\n"); break;
                case '\r': result.Append("\\r"); break;
                case '\t': result.Append("\\t"); break;
                case '\v': result.Append("\\v"); break;
                default:
                    if (character >= ' ' && character <= '~')
                    {
                        result.Append(character);
                    }
                    else
                    {
                        result.Append("\\u").Append(((int)character).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
                    }
                    break;
            }
        }

        result.Append('"');
        return result.ToString();
    }

    public static string ValueExpression(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => Literal(value.GetString()),
        JsonValueKind.Number when value.TryGetInt32(out var i) => i.ToString(System.Globalization.CultureInfo.InvariantCulture),
        JsonValueKind.Number when value.TryGetInt64(out var l) => l.ToString(System.Globalization.CultureInfo.InvariantCulture) + "L",
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => "null",
        JsonValueKind.Array or JsonValueKind.Object => "System.Text.Json.JsonSerializer.Deserialize<object>(" + Literal(value.GetRawText()) + ")!",
        _ => "null"
    };

    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    { "class", "namespace", "public", "private", "void", "string", "object", "int", "bool", "return", "event", "params", "base", "this", "new", "default", "operator", "ref", "out", "in", "var", "if", "else", "switch", "case", "for", "foreach", "while", "do", "try", "catch", "finally", "throw", "using", "static", "readonly", "const", "enum", "struct", "interface", "delegate", "record", "null", "true", "false" };
}
