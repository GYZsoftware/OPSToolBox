namespace OpsToolbox.Core
{
    public interface IOpsOperation
    {
        string Name { get; }
        OperationResult Run();
    }
}
