using KeyMacro.Core.Models;

namespace KeyMacro.Core.Playback;

public interface IInputSynthesizer
{
    void Send(MacroStep step);

    void ReleaseKey(KeyStep key);

    void ReleaseMouseButton(MouseButton button);
}
