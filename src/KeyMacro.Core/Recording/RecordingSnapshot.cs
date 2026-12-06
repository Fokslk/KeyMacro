namespace KeyMacro.Core.Recording;

public sealed record RecordingSnapshot(bool IsRecording, TimeSpan Elapsed, int EventCount);
