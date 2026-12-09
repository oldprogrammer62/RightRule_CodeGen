using System.Text.Json;

namespace RightRule_CodeGen;

internal sealed class JsonInputReader(CodeGenOptions options)
{
    public JsonDocument Read(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (Path.IsPathRooted(fileName)) return ReadFullPath(fileName);

        var path = Path.GetFullPath(Path.Combine(options.InputDirectory, fileName));
        var root = Path.GetFullPath(options.InputDirectory) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(path, Path.GetFullPath(options.InputDirectory), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Input file must be located in the configured input directory.", nameof(fileName));
        return ReadFullPath(path);
    }

    public static JsonDocument ReadFullPath(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!Path.IsPathRooted(filePath)) throw new ArgumentException("A full path to the input file is required.", nameof(filePath));
        var path = Path.GetFullPath(filePath);
        if (!File.Exists(path)) throw new FileNotFoundException($"Input file '{path}' was not found.", path);
        try { return JsonDocument.Parse(File.ReadAllText(path)); }
        catch (JsonException ex) { throw new InvalidDataException($"Input file '{path}' is not valid JSON: {ex.Message}", ex); }
    }
}
