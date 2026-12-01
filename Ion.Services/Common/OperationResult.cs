namespace Ion.Services.Common
{
    public sealed class OperationResult
    {
        public bool Success { get; private init; }

        public string Message { get; private init; } = string.Empty;

        public static OperationResult Ok(string message = "") => new() { Success = true, Message = message };

        public static OperationResult Fail(string message) => new() { Success = false, Message = message };
    }
}
