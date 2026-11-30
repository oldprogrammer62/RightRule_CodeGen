private bool RegisterData_Person()
{
    var Name = "John";
    rr.DataService.RegisterData("Name", Name);
    var Surname = "Smith";
    rr.DataService.RegisterData("Surname", Surname);
    var Age = 20;
    rr.DataService.RegisterData("Age", Age);
    return true;
}

private bool RegisterData_Order()
{
    var value = 500;
    rr.DataService.RegisterData("value", value);
    return true;
}

private bool RegisterData_DiscountValues()
{
    var LowValueOrder = 10;
    rr.DataService.RegisterData("LowValueOrder", LowValueOrder);
    var HighValueOrder = 25;
    rr.DataService.RegisterData("HighValueOrder", HighValueOrder);
    var HighestValueOrder = 50;
    rr.DataService.RegisterData("HighestValueOrder", HighestValueOrder);
    var NewCustomerOrder = 2;
    rr.DataService.RegisterData("NewCustomerOrder", NewCustomerOrder);
    return true;
}

private bool RegisterData_OrderHistory()
{
    var NumberOfOrders = 1;
    rr.DataService.RegisterData("NumberOfOrders", NumberOfOrders);
    return true;
}

