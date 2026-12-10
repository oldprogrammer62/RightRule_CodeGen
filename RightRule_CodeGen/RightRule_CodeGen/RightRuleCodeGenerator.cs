using System.Text;
using System.Text.Json;

namespace RightRule_CodeGen;

/// <summary>Generates C# registration and application snippets from RightRule JSON exports.</summary>
public sealed class RightRuleCodeGenerator
{
    private readonly JsonInputReader? _reader;

    public RightRuleCodeGenerator()
    {
        _reader = null;
    }

    public RightRuleCodeGenerator(CodeGenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _reader = new JsonInputReader(options);
    }

    /// <summary>Generates rule registration methods and an ApplyRules method for one or more export files.</summary>
    public string GenerateRules(IEnumerable<string> fileNames, RuleApplicationType? applicationType = null)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        ValidateApplicationType(applicationType);
        var contexts = new List<(string Name, List<JsonElement> Rules)>();
        foreach (var file in fileNames)
        {
            using var document = ReadInputFile(file);
            var root = document.RootElement;
            var explicitContexts = JsonHelpers.Find(root, "Contexts", "RuleContexts");
            var found = explicitContexts is { ValueKind: JsonValueKind.Array }
                ? explicitContexts.Value.EnumerateArray().Select(x => x.Clone()).ToArray()
                : root.ValueKind == JsonValueKind.Array ? [] : [root.Clone()];
            if (found.Length == 0 && root.ValueKind == JsonValueKind.Array)
            {
                foreach (var grouping in root.EnumerateArray().GroupBy(r => JsonHelpers.String(r, "Context", "ContextName") ?? "", StringComparer.Ordinal))
                {
                    if (string.IsNullOrWhiteSpace(grouping.Key)) throw new InvalidDataException($"A rule in '{file}' has no context.");
                    contexts.Add((grouping.Key, grouping.Select(r => r.Clone()).ToList()));
                }
                continue;
            }
            foreach (var context in found)
            {
                var name = JsonHelpers.String(context, "Name", "Context", "ContextName");
                if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException($"A context in '{file}' has no name.");
                var rules = JsonHelpers.Collection(context, "Rules", "RuleSet").Select(x => x.Clone()).ToList();
                contexts.Add((name, rules));
            }
        }
        if (contexts.Count == 0) throw new InvalidDataException("No rule contexts were found in the input files.");

        var output = new StringBuilder();
        AppendUsingDirectives(output);
        var distinctContexts = contexts.GroupBy(x => x.Name, StringComparer.Ordinal).Select(group => (Name: group.Key, Rules: group.SelectMany(item => item.Rules).ToList())).ToArray();
        var appliedRuleType = "RightRule.RightRuleResult<IProcessedRule>";
        output.AppendLine("private bool RegisterRules(IRightRuleSession rr)")
            .AppendLine("{")
            .AppendLine("    var registrationSucceeded = true;");
        foreach (var (name, _) in distinctContexts)
            output.AppendLine($"    registrationSucceeded = RegisterRules_{JsonHelpers.Identifier(name)}(rr) && registrationSucceeded;");
        output.AppendLine("    return registrationSucceeded;")
            .AppendLine("}").AppendLine();

        foreach (var (name, rules) in distinctContexts)
        {
            output.AppendLine($"private bool RegisterRules_{JsonHelpers.Identifier(name)}(IRightRuleSession rr)")
                .AppendLine("{");
            for (var index = 0; index < rules.Count; index++) AppendRule(output, rules[index], index + 1);
            output.AppendLine("    return true;").AppendLine("}").AppendLine();
        }
        AppendFlowControlMethods(output, distinctContexts);
        output.AppendLine($"public List<{appliedRuleType}> ApplyRules(IRightRuleSession rr, string contextName, RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum? evaluationType)").AppendLine("{")
            .AppendLine("    if (string.IsNullOrWhiteSpace(contextName)) return new List<" + appliedRuleType + ">();")
            .AppendLine("    evaluationType ??= RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.FIRST;")
            .AppendLine("    var results = rr.RuleService.ApplyRules(contextName, evaluationType.Value);")
            .AppendLine("    return results ?? new List<" + appliedRuleType + ">();");
        output.AppendLine("}");
        return output.ToString();
    }

    /// <summary>Generates data registration methods for one or more data export files.</summary>
    public string GenerateData(IEnumerable<string> fileNames, DataRegistrationType registrationType = DataRegistrationType.Variables)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        var sets = new List<(string Name, JsonElement Data)>();
        foreach (var file in fileNames)
        {
            using var document = ReadInputFile(file);
            var root = document.RootElement;
            var named = JsonHelpers.Find(root, "Datasets", "DataSets", "Data");
            var found = named is { ValueKind: JsonValueKind.Array }
                ? named.Value.EnumerateArray().Select(x => x.Clone()).ToArray()
                : root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().Select(x => x.Clone()).ToArray() : [];
            if (found.Length == 0 && root.ValueKind == JsonValueKind.Object) found = [root.Clone()];
            foreach (var dataset in found)
            {
                var name = JsonHelpers.String(dataset, "Name", "Dataset", "DatasetName");
                if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException($"A dataset in '{file}' has no name.");
                var data = JsonHelpers.Find(dataset, "Values", "Items", "DataItems", "Data", "Variables") ?? dataset;
                sets.Add((name, data.Clone()));
            }
        }
        if (sets.Count == 0) throw new InvalidDataException("No datasets were found in the input files.");

        var output = new StringBuilder();
        AppendUsingDirectives(output);
        output.AppendLine("private bool RegisterData(IRightRuleSession rr)")
            .AppendLine("{");
        foreach (var (name, _) in sets.DistinctBy(x => x.Name, StringComparer.Ordinal))
            output.AppendLine($"    if (!RegisterData_{JsonHelpers.Identifier(name)}(rr)) return false;");
        output.AppendLine("    return true;").AppendLine("}").AppendLine();
        foreach (var (name, data) in sets)
        {
            output.AppendLine($"private bool RegisterData_{JsonHelpers.Identifier(name)}(IRightRuleSession rr)")
                .AppendLine("{");
            if (registrationType == DataRegistrationType.Dictionary)
            {
                output.AppendLine("    var data = new Dictionary<string, object>(StringComparer.Ordinal)").AppendLine("    {");
                foreach (var (key, value) in DataEntries(data)) output.AppendLine($"        [{JsonHelpers.Literal(key)}] = {JsonHelpers.ValueExpression(value)},");
                output.AppendLine("    };").AppendLine($"    rr.DataService.RegisterData({JsonHelpers.Literal(name)}, data);");
            }
            else
            {
                var variableNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (key, value) in DataEntries(data))
                {
                    var variable = JsonHelpers.UniqueIdentifier(key, variableNames);
                    output.AppendLine($"    var {variable} = {JsonHelpers.ValueExpression(value)};")
                        .AppendLine($"    rr.DataService.RegisterData({JsonHelpers.Literal(key)}, {variable});");
                }
            }
            output.AppendLine("    return true;").AppendLine("}").AppendLine();
        }
        return output.ToString();
    }

    public string GenerateRules(string fileName, RuleApplicationType? applicationType = null) => GenerateRules([fileName], applicationType);
    public string GenerateData(string fileName, DataRegistrationType registrationType = DataRegistrationType.Variables) => GenerateData([fileName], registrationType);

    /// <summary>Generates and returns rule source code.</summary>
    public string ProcessRules(IEnumerable<string> fileNames, RuleApplicationType? applicationType = null)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        var inputs = fileNames.ToArray();
        if (inputs.Length == 0) throw new ArgumentException("At least one input file is required.", nameof(fileNames));
        var source = GenerateRules(inputs, applicationType);
        return source;
    }

    /// <summary>Generates and returns data source code.</summary>
    public string ProcessData(IEnumerable<string> fileNames, DataRegistrationType registrationType = DataRegistrationType.Variables)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        var inputs = fileNames.ToArray();
        if (inputs.Length == 0) throw new ArgumentException("At least one input file is required.", nameof(fileNames));
        var source = GenerateData(inputs, registrationType);
        return source;
    }

    public string ProcessRules(string fileName, RuleApplicationType? applicationType = null) => ProcessRules([fileName], applicationType);
    public string ProcessData(string fileName, DataRegistrationType registrationType = DataRegistrationType.Variables) => ProcessData([fileName], registrationType);

    private JsonDocument ReadInputFile(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (Path.IsPathRooted(fileName)) return JsonInputReader.ReadFullPath(fileName);
        if (_reader is null)
            throw new ArgumentException("A generator created without an input directory requires a full path to each input file.", nameof(fileName));
        return _reader.Read(fileName);
    }

    private static void AppendUsingDirectives(StringBuilder output)
    {
        output.AppendLine("using System;")
            .AppendLine("using System.Collections.Generic;")
            .AppendLine("using RightRule;")
            .AppendLine("using RightRule.Models;")
            .AppendLine("using RightRule.ServiceRegister;")
            .AppendLine("using RightRule.LanguageProcessor;")
            .AppendLine();
    }

    private static void AppendRule(StringBuilder output, JsonElement rule, int registrationNumber)
    {
        var number = JsonHelpers.Find(rule, "Number", "RuleNumber") is { } n ? JsonHelpers.ValueExpression(n) : "0";
        var name = JsonHelpers.String(rule, "Name", "RuleName") ?? "";
        var context = JsonHelpers.String(rule, "Context", "ContextName") ?? "";
        var statement = JsonHelpers.String(rule, "Statement", "Condition") ?? "";
        var decision = JsonHelpers.String(rule, "Decision", "Action") ?? "";
        var decisionData = JsonHelpers.Find(rule, "DecisionData") is { } dd ? JsonHelpers.StringContent(dd) : "{}";
        var optionalData = JsonHelpers.Find(rule, "OptionalData") is { } od ? JsonHelpers.StringContent(od) : "{}";
        var registrationVariable = registrationNumber == 1 ? "ruleRegistration" : $"ruleRegistration{registrationNumber}";
        output.AppendLine($"    var {registrationVariable} = rr.RuleService.BuildRule()")
            .AppendLine($"        .Number({number})").AppendLine($"        .Name({JsonHelpers.Literal(name)})")
            .AppendLine($"        .Context({JsonHelpers.Literal(context)})").AppendLine($"        .Statement({JsonHelpers.Literal(statement)})")
            .AppendLine($"        .Decision({JsonHelpers.Literal(decision)})").AppendLine($"        .DecisionData({JsonHelpers.Literal(decisionData)})")
            .AppendLine($"        .OptionalData({JsonHelpers.Literal(optionalData)})").AppendLine("        .Build()")
            .AppendLine("        .Register(rr.RuleService);")
            .AppendLine($"    if ({registrationVariable}.Status != RegistrationStatusEnum.SUCCESS) return false;");
    }

    private static void AppendFlowControlMethods(StringBuilder output, IEnumerable<(string Name, List<JsonElement> Rules)> contexts)
    {
        using var stream = typeof(RightRuleCodeGenerator).Assembly.GetManifestResourceStream("RightRule_CodeGen.CodeTemplates.FlowControlMethod_Template.txt")
            ?? throw new InvalidOperationException("The flow control method template is unavailable.");
        using var reader = new StreamReader(stream);
        var template = reader.ReadToEnd();
        var helperStart = template.IndexOf("    private RightRuleResult<IProcessedRule>? GetPriorityRule", StringComparison.Ordinal);
        if (helperStart < 0) throw new InvalidOperationException("The flow control template has no priority helper.");
        var decisionTemplate = template[..helperStart];
        var helperTemplate = template[helperStart..];
        foreach (var (name, rules) in contexts)
        {
            var cases = rules.Select(rule => JsonHelpers.String(rule, "Decision", "Action"))
                .Where(decision => !string.IsNullOrWhiteSpace(decision))
                .Distinct(StringComparer.Ordinal)
                .Select(decision => $"            case {JsonHelpers.Literal(decision)}: break;");
            output.AppendLine(decisionTemplate.Replace("{{CONTEXT_IDENTIFIER}}", JsonHelpers.Identifier(name), StringComparison.Ordinal)
                .Replace("{{DECISION_CASES}}", string.Join(Environment.NewLine, cases), StringComparison.Ordinal));
        }
        output.AppendLine(helperTemplate);
    }
    private static void ValidateApplicationType(RuleApplicationType? type)
    {
        if (type is { } value && !Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(type));
    }

    private static IEnumerable<(string Key, JsonElement Value)> DataEntries(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Object)
            return data.EnumerateObject().Select(p => (p.Name, p.Value)).ToArray();
        if (data.ValueKind == JsonValueKind.Array)
            return data.EnumerateArray().Select((item, index) => (JsonHelpers.String(item, "Name", "Key") ?? $"value{index}", JsonHelpers.Find(item, "Value") ?? item)).ToArray();
        return [];
    }
}
