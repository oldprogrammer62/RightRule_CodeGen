using System.Text;
using System.Text.Json;

namespace RightRule_CodeGen;

/// <summary>Generates C# registration and application snippets from RightRule JSON exports.</summary>
public sealed class RightRuleCodeGenerator
{
    private readonly JsonInputReader _reader;
    public RightRuleCodeGenerator(CodeGenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _reader = new JsonInputReader(options);
    }

    /// <summary>Generates rule registration methods and an ApplyRules method for one or more export files.</summary>
    public string GenerateRules(IEnumerable<string> fileNames, RuleApplicationType? applicationType = null)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        var contexts = new List<(string Name, List<JsonElement> Rules)>();
        foreach (var file in fileNames)
        {
            using var document = _reader.Read(file);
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
        output.AppendLine("private bool RegisterRules(IRightRuleSession rr)")
            .AppendLine("{");
        foreach (var (name, _) in contexts.DistinctBy(x => x.Name, StringComparer.Ordinal))
            output.AppendLine($"    if (!RegisterRules_{JsonHelpers.Identifier(name)}(rr)) return false;");
        output.AppendLine("    return true;").AppendLine("}").AppendLine();
        foreach (var (name, rules) in contexts)
        {
            output.AppendLine($"private bool RegisterRules_{JsonHelpers.Identifier(name)}(IRightRuleSession rr)")
                .AppendLine("{");
            for (var index = 0; index < rules.Count; index++) AppendRule(output, rules[index], index + 1);
            output.AppendLine("    return true;").AppendLine("}").AppendLine();
        }
        output.AppendLine("private bool ApplyRules(IRightRuleSession rr, string contextName)").AppendLine("{")
            .AppendLine("    switch (contextName)").AppendLine("    {");
        foreach (var (name, _) in contexts.DistinctBy(x => x.Name, StringComparer.Ordinal))
            output.AppendLine($"        case {JsonHelpers.Literal(name)}:").AppendLine($"            if (!RegisterRules_{JsonHelpers.Identifier(name)}(rr)) return false;").AppendLine("            break;");
        output.AppendLine("        default:").AppendLine("            return false;").AppendLine("    }");
        AppendApply(output, applicationType ?? RuleApplicationType.Single);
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
            using var document = _reader.Read(file);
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
        var effectiveApplicationType = applicationType ?? RuleApplicationType.Single;
        var source = GenerateRules(inputs, effectiveApplicationType);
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
            .AppendLine("        .Register(rr.RuleService);");
    }

    private static void AppendApply(StringBuilder output, RuleApplicationType type)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (type == RuleApplicationType.Single)
            output.AppendLine("    var result = rr.RuleService.ApplyRule(contextName);").AppendLine("    return result is not null;");
        else
            output.AppendLine($"    var result = rr.RuleService.ApplyRules(contextName, RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.{type.ToString().ToUpperInvariant()});")
                .AppendLine("    return result is not null && result.Count > 0;");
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
