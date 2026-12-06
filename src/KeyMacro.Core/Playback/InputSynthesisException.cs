namespace KeyMacro.Core.Playback;

public sealed class InputSynthesisException : Exception
{
    public InputSynthesisException(string message, int errorCode)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public int ErrorCode { get; }
}
