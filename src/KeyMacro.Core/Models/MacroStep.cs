using System.Text.Json.Serialization;

namespace KeyMacro.Core.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(KeyDownStep), "keyDown")]
[JsonDerivedType(typeof(KeyUpStep), "keyUp")]
[JsonDerivedType(typeof(TextStep), "text")]
[JsonDerivedType(typeof(MouseMoveStep), "mouseMove")]
[JsonDerivedType(typeof(MouseButtonDownStep), "mouseButtonDown")]
[JsonDerivedType(typeof(MouseButtonUpStep), "mouseButtonUp")]
[JsonDerivedType(typeof(MouseWheelStep), "mouseWheel")]
[JsonDerivedType(typeof(DelayStep), "delay")]
public abstract class MacroStep
{
    public abstract MacroStep Clone();
}
