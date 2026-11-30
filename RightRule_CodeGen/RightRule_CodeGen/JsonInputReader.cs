using System.Text.Json;

namespace RightRule_CodeGen;

internal sealed class JsonInputReader(CodeGenOptions options)
{
    public JsonDocument Read(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        var path = Path.GetFullPath(Path.Combine(options.InputDirectory, fileName));
        var root = Path.GetFullPath(options.InputDirectory) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(path, Path.GetFullPath(options.InputDirectory), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Input file must be located in the configured input directory.", nameof(fileName));
        if (!File.Exists(path)) throw new FileNotFoundException($"Input file '{fileName}' was not found in '{options.InputDirectory}'.", path);
        try { return JsonDocument.Parse(File.ReadAllText(path)); }
        catch (JsonException ex) { throw new InvalidDataException($"Input file '{fileName}' is not valid JSON: {ex.Message}", ex); }
    }
}
