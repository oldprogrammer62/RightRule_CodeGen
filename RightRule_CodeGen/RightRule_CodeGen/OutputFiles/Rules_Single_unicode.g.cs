private bool RegisterRules_Caf_()
{
    var ruleRegistration = rr.RuleService.BuildRule()
        .Number(1)
        .Name("R\u00E8gle")
        .Context("Caf\u00E9")
        .Statement("true")
        .Decision("\u00C9ligible")
        .DecisionData("{}")
        .OptionalData("{}")
        .Build()
        .Register(rr.RuleService);
    return true;
}

private bool ApplyRules(string contextName)
{
    switch (contextName)
    {
        case "Caf\u00E9":
            if (!RegisterRules_Caf_()) return false;
            break;
        default:
            return false;
    }
    var result = rr.RuleService.ApplyRule(contextName);
    return result is not null;
}
