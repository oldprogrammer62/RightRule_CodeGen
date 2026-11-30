private bool RegisterData_Person()
{
    var data = new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["Name"] = "John",
        ["Surname"] = "Smith",
        ["Age"] = 20,
    };
    rr.DataService.RegisterData("Person", data);
    return true;
}

private bool RegisterData_Order()
{
    var data = new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["value"] = 500,
    };
    rr.DataService.RegisterData("Order", data);
    return true;
}

private bool RegisterData_DiscountValues()
{
    var data = new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["LowValueOrder"] = 10,
        ["HighValueOrder"] = 25,
        ["HighestValueOrder"] = 50,
        ["NewCustomerOrder"] = 2,
    };
    rr.DataService.RegisterData("DiscountValues", data);
    return true;
}

private bool RegisterData_OrderHistory()
{
    var data = new Dictionary<string, object>(StringComparer.Ordinal)
    {
        ["NumberOfOrders"] = 1,
    };
    rr.DataService.RegisterData("OrderHistory", data);
    return true;
}

