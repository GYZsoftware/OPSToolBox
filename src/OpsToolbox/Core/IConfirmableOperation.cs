namespace OpsToolbox.Core
{
    /// <summary>
    /// Implemented by operations that need an explicit confirmation from the user
    /// before they run (e.g. reboot operations).
    /// </summary>
    public interface IConfirmableOperation
    {
        string ConfirmTitle { get; }
        string ConfirmMessage { get; }
    }
}
