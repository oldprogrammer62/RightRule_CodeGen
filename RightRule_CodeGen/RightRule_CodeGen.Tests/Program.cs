using RightRule.Models;
using Xunit;

namespace RightRule_CodeGen.Tests;

public sealed class RightRuleCodeGeneratorTests
{
    private static readonly string SolutionDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
    private static readonly string InputDirectory = Path.Combine(SolutionDirectory, "RightRule_CodeGen", "InputSamples");
    private static readonly string OutputDirectory = Path.Combine(Directory.GetParent(InputDirectory)!.FullName, "OutputFiles");
    private readonly RightRuleCodeGenerator _generator = new(new CodeGenOptions(InputDirectory));

    [Fact]
    public void GenerateRules_GroupsRulesByContextAndIncludesApplyMethod()
    {
        var result = _generator.ProcessRules("Sample-rules.json", RuleApplicationType.ANY);

        Assert.Contains("private bool RegisterRules_NewCustomer(IRightRuleSession rr)", result);
        Assert.Contains("private bool RegisterRules_PlaceOrder(IRightRuleSession rr)", result);
        Assert.Contains(".Name(\"CustomerAllowed\")", result);
        Assert.Contains("var ruleRegistration2 =", result);
        Assert.Contains(".Statement(\"Person.Age >= 21\")", result);
        Assert.Contains("public List<RightRule.RightRuleResult<IProcessedRule>> ApplyRules(IRightRuleSession rr, string contextName, RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum? evaluationType = RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.ANY)", result);
        Assert.Contains("EvaluationTypeEnum.ANY", result);
    }

    [Fact]
    public void GenerateRules_DefaultsToFirstWhenNoApplyTypeIsSpecified()
    {
        var result = _generator.GenerateRules("Sample-rules.json");

        Assert.Contains("public List<RightRule.RightRuleResult<IProcessedRule>> ApplyRules(IRightRuleSession rr, string contextName, RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum? evaluationType = RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.FIRST)", result);
        Assert.Contains("evaluationType ??= RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.FIRST;", result);
        Assert.Contains("rr.RuleService.ApplyRules(contextName, evaluationType.Value)", result);
        Assert.DoesNotContain("rr.RuleService.ApplyRule(contextName);", result);
    }

    [Fact]
    public void GenerateData_VariablesRegistersEachDataItem()
    {
        var result = _generator.ProcessData("Sample-data.json", DataRegistrationType.Variables);

        Assert.Contains("private bool RegisterData_Person(IRightRuleSession rr)", result);
        Assert.Contains("var Age = 20;", result);
        Assert.Contains("RegisterData(\"Age\", Age)", result);
    }

    [Fact]
    public void GenerateData_DictionaryRegistersTheDatasetDictionary()
    {
        var result = _generator.ProcessData("Sample-data.json", DataRegistrationType.Dictionary);

        Assert.Contains("new Dictionary<string, object>(StringComparer.Ordinal)", result);
        Assert.Contains("RegisterData(\"Person\", data)", result);
    }

    [Fact]
    public void GenerateData_VariablesUsesUniqueIdentifiersForSanitizedDuplicateKeys()
    {
        var inputDirectory = Path.Combine(Path.GetTempPath(), "RightRule_CodeGen.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(inputDirectory);
        try
        {
            File.WriteAllText(Path.Combine(inputDirectory, "data.json"), "[{\"DatasetName\":\"Values\",\"DataItems\":[{\"Key\":\"some-key\",\"Value\":1},{\"Key\":\"some key\",\"Value\":2},{\"Key\":\"class\",\"Value\":3}]}]");
            var generator = new RightRuleCodeGenerator(new CodeGenOptions(inputDirectory));

            var result = generator.GenerateData("data.json");

            Assert.Contains("var some_key = 1;", result);
            Assert.Contains("var some_key2 = 2;", result);
            Assert.Contains("var @class = 3;", result);
        }
        finally
        {
            Directory.Delete(inputDirectory, recursive: true);
        }
    }

    [Fact]
    public void GenerateRules_UsesAsciiOutputForUnicodeInput()
    {
        var inputDirectory = Path.Combine(Path.GetTempPath(), "RightRule_CodeGen.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(inputDirectory);
        try
        {
            File.WriteAllText(Path.Combine(inputDirectory, "unicode.json"), "[{\"Number\":1,\"Name\":\"Règle\",\"Context\":\"Café\",\"Decision\":\"Éligible\",\"Statement\":\"true\"}]");
            var generator = new RightRuleCodeGenerator(new CodeGenOptions(inputDirectory));

            var result = generator.ProcessRules("unicode.json");

            Assert.Contains("RegisterRules_Caf_(IRightRuleSession rr)", result);
            Assert.All(result, character => Assert.True(character <= 127, $"Found non-ASCII character U+{(int)character:X4}."));
        }
        finally
        {
            Directory.Delete(inputDirectory, recursive: true);
        }
    }

    [Fact]
    public void GenerateRules()
    {
        var generator = new RightRuleCodeGenerator();

        string path = @"C:\temp\Session1-rules2.json";

        var result = generator.GenerateRules(path);

        Assert.NotNull(result);
    }
}
