namespace RightRule_CodeGen;

/// <summary>Settings shared by the source generators.</summary>
public sealed class CodeGenOptions
{
    public CodeGenOptions(string inputDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputDirectory);
        InputDirectory = Path.GetFullPath(inputDirectory);
    }

    public string InputDirectory { get; }
}

public enum RuleApplicationType
{
    FIRST,
    ANY,
    ALL
}

public enum DataRegistrationType
{
    Variables,
    Dictionary
}
