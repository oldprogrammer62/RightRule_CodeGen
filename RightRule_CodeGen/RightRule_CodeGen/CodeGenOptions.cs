namespace RightRule_CodeGen;

/// <summary>Settings shared by the source generators.</summary>
public sealed class CodeGenOptions
{
    public CodeGenOptions(string inputDirectory, string? outputDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputDirectory);
        InputDirectory = Path.GetFullPath(inputDirectory);
        var inputParentDirectory = Directory.GetParent(InputDirectory)?.FullName ?? InputDirectory;
        OutputDirectory = Path.GetFullPath(outputDirectory ?? Path.Combine(inputParentDirectory, "OutputFiles"));
    }

    public string InputDirectory { get; }
    public string OutputDirectory { get; }

}

public enum RuleApplicationType
{
    Single,
    First,
    Any,
    All
}

public enum DataRegistrationType
{
    Variables,
    Dictionary
}
