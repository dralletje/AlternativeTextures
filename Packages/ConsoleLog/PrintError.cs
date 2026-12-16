using System;
using System.Diagnostics;
using System.Text;
using ConsoleLog.Strings;

namespace ConsoleLog;

public class ErrorPrinter(Exception exception, int maxdepth, int depth) : ITextComponent
{
    public void RenderText(ref TextBuilder Text)
    {
        var st = new StackTrace(exception, true);
        var frames = st.GetFrames() ?? [];

        Text += $"{exception.GetType().Name.Blue()} {"{".BrightBlack()}";

        using (Text.Indent())
        {
            Text += exception.Message.Red().Bold();

            using (Text.Indent())
            {
                foreach (
                    var line in from frame in frames
                    let method = frame.GetMethod()
                    let type = method?.DeclaringType
                    where type is not null
                    let typeName = type.FullName ?? type.Name
                    where
                        !(
                            typeName.StartsWith("System.")
                            || typeName.StartsWith("Microsoft.")
                        )
                    let methodName = $"{typeName}.{method?.Name}"
                    let file = frame.GetFileName()
                    let line = frame.GetFileLineNumber()
                    let fileInfo = (
                        file != null
                            ? Colors.BrightBlack($" in {file.Blue()}:{line}")
                            : string.Empty
                    )
                    select Colors.BrightBlack($"at {methodName}{fileInfo}")
                )
                {
                    Text += line;
                }
            }

            foreach (var field in Members.FieldsOf(exception))
            {
                Text += "";
                Text +=
                    $"{field.Name.Yellow()}: {new InspectComponent(field.Value, maxdepth: maxdepth, depth: depth + 1)}";
            }
            if (exception.InnerException is { } InnerException)
            {
                Text += "";
                Text +=
                    $"{"InnerException".Yellow()}: {new InspectComponent(InnerException, maxdepth: maxdepth, depth: depth + 1)}";
            }
        }
        Text += "}".BrightBlack();
    }
}
