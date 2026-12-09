using Grievance.ApiTests;

try
{
    await ApiFlowRunner.RunAsync(args);
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine("API flow test failed:");
    Console.Error.WriteLine(exception);
    return 1;
}
