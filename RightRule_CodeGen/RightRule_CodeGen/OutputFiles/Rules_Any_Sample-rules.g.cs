private bool RegisterRules_NewCustomer()
{
    var ruleRegistration = rr.RuleService.BuildRule()
        .Number(1)
        .Name("CustomerAllowed")
        .Context("NewCustomer")
        .Statement("Person.Age >= 21")
        .Decision("Allowed")
        .DecisionData("")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    var ruleRegistration2 = rr.RuleService.BuildRule()
        .Number(2)
        .Name("CustomerNotAllowed")
        .Context("NewCustomer")
        .Statement("Person.Age < 21")
        .Decision("NotAllowed")
        .DecisionData("")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    return true;
}

private bool RegisterRules_PlaceOrder()
{
    var ruleRegistration = rr.RuleService.BuildRule()
        .Number(1)
        .Name("NewCustLowValue")
        .Context("PlaceOrder")
        .Statement("OrderHistory.NumberOfOrders < 3 and Order.value < 100")
        .Decision("NewCustLowValue")
        .DecisionData("{Discount: $DiscountValues.LowValueOrder}")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    var ruleRegistration2 = rr.RuleService.BuildRule()
        .Number(2)
        .Name("NewCustHighValue")
        .Context("PlaceOrder")
        .Statement("OrderHistory.NumberOfOrders < 3 and Order.value >= 100")
        .Decision("NewCustHighValue")
        .DecisionData("{Discount: $DiscountValues.HighValueOrder}")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    var ruleRegistration3 = rr.RuleService.BuildRule()
        .Number(3)
        .Name("ExistCustLowValue")
        .Context("PlaceOrder")
        .Statement("OrderHistory.NumberOfOrders >= 3 and Order.Value < 100")
        .Decision("ExistingCustLowValue")
        .DecisionData("{Discount: $DiscountValues.HighValueOrder}")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    var ruleRegistration4 = rr.RuleService.BuildRule()
        .Number(4)
        .Name("ExistingCustHighValue")
        .Context("PlaceOrder")
        .Statement("OrderHistory.NumberOfOrders >= 3 and Order.value >= 100")
        .Decision("ExistingCustHighValue")
        .DecisionData("{Discount: $DiscountValues.HighestValueOrder}")
        .OptionalData("")
        .Build()
        .Register(rr.RuleService);
    return true;
}

private bool ApplyRules(string contextName)
{
    switch (contextName)
    {
        case "NewCustomer":
            if (!RegisterRules_NewCustomer()) return false;
            break;
        case "PlaceOrder":
            if (!RegisterRules_PlaceOrder()) return false;
            break;
        default:
            return false;
    }
    var result = rr.RuleService.ApplyRules(contextName, RightRule.LanguageProcessor.Evaluator.EvaluationTypeEnum.ANY);
    return result is not null && result.Count > 0;
}
