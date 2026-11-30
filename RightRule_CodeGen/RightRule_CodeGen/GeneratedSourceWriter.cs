namespace RightRule_CodeGen;

/// <summary>Writes generated C# source files to the configured output directory.</summary>
internal sealed class GeneratedSourceWriter(CodeGenOptions options)
{
    public string Write(string category, string fileName, string source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(source);

        var safeName = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            throw new ArgumentException("An input file name must contain a base name.", nameof(fileName));
        }

        Directory.CreateDirectory(options.OutputDirectory);
        var outputPath = Path.Combine(options.OutputDirectory, $"{category}_{safeName}.g.cs");
        File.WriteAllText(outputPath, source);
        return outputPath;
    }
}
