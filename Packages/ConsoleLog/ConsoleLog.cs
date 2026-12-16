using System.Collections;
using System.Runtime.CompilerServices;
using System.Text;
using ConsoleLog.Strings;

namespace ConsoleLog;

static class Util
{
    public static string FullName(this Type type)
    {
        if (type.IsGenericType)
        {
            var genericArgs = type.GetGenericArguments();
            var typeName =
                type.Name.Split('`')[0]
                + "<"
                + string.Join(", ", genericArgs.Select(t => t.Name))
                + ">";
            return typeName;
        }
        else
        {
            return type.Name;
        }
    }

    public static string TechnicolorFullName(this Type type)
    {
        if (type.IsAnonymousType())
        {
            return "Anonymous".BrightBlack();
        }
        if (type.IsGenericType)
        {
            var genericArgs = type.GetGenericArguments();
            var genericPart = "<" + string.Join(", ", genericArgs.Select(t => t.Name)) + ">";
            var typeName = type.Name.Split('`')[0].Blue() + genericPart.BrightBlack();
            return typeName;
        }
        else
        {
            return type.Name.Blue();
        }
    }

    /// https://stackoverflow.com/questions/2483023/how-to-test-if-a-type-is-anonymous
    public static bool IsAnonymousType(this Type type)
    {
        return Attribute.IsDefined(
                type,
                typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute),
                false
            )
            && type.IsGenericType
            && type.Name.Contains("AnonymousType")
            && (type.Name.StartsWith("<>") || type.Name.StartsWith("VB$"))
            && (type.Attributes & System.Reflection.TypeAttributes.NotPublic)
                == System.Reflection.TypeAttributes.NotPublic;
    }
}

[InterpolatedStringHandler]
public ref struct InspectString(int literalLength, int formattedCount)
{
    private readonly StringBuilder _builder = new StringBuilder(literalLength);

    public void AppendLiteral(string s)
    {
        _builder.Append(s);
    }

    public void AppendFormatted<T>(T value, string? format = null)
    {
        if (format == "raw")
        {
            _builder.Append(value);
        }
        else
        {
            var textBuilder = new TextBuilder(_builder);
            textBuilder += new InspectComponent(value);
        }
    }

    public override string ToString() => _builder.ToString();
}

public static class PrettyPrint
{
    extension(Console)
    {
        public static void Log(InspectString message)
        {
            Console.WriteLine(message.ToString());
        }
    }

    public static void Log<T>(T message, params object?[] args)
    {
        var parameters = (object?[])[message, .. args];
        var as_string = string.Join(" ", parameters.Select(x => x is string s ? s : Inspect(x)));
        Console.WriteLine(as_string);
    }

    public static string InspectFormat(InspectString message)
    {
        return message.ToString();
    }

    public static bool ContainsNewline(string text, int maxScanLength = 256)
    {
        return text.AsSpan(0, Math.Min(text.Length, maxScanLength)).IndexOfAny('\n', '\r') >= 0;
    }

    public static string Inspect(object? value, int maxdepth = 3, int depth = 0) =>
        TextBuilder.Render(new InspectComponent(value, maxdepth, depth));
}

public record InspectComponent(object? value, int maxdepth = 3, int depth = 0) : ITextComponent
{
    public void RenderText(ref TextBuilder Text)
    {
        switch (value)
        {
            case null:
                Text += "null".Green();
                break;
            case string text when text.Length > 256 || PrettyPrint.ContainsNewline(text):
                Text += "\"\"\"".Green().Bold();
                Text += text.Green().Bold();
                Text += "\"\"\"".Green().Bold();
                break;
            case string text:
                Text += $"\"{text}\"".Green();
                break;
            case bool isTrue:
                Text += isTrue ? "true".Cyan() : "false".Cyan();
                break;
            case char character:
                Text += $"'{character}'".Green();
                break;
            case decimal or Enum:
            case not null when value.GetType().IsPrimitive:
                Text += value.ToString()!.Cyan();
                break;
            case Exception exception:
                Text += new ErrorPrinter(exception, maxdepth, depth);
                break;
            case IFormattable when maxdepth == depth:
                Text += $"{value.GetType().TechnicolorFullName()} {new InspectComponent(value.ToString())}";
                break;
            case ICollection collection:
                RenderCollection(ref Text, collection);
                break;
            default:
                RenderMembers(ref Text, value);
                break;
        }
    }

    InspectComponent Deeper(object? inner) => new(inner, maxdepth, depth + 1);

    void RenderCollection(ref TextBuilder Text, ICollection collection)
    {
        var type = collection.GetType().TechnicolorFullName();
        if (collection.Count == 0)
        {
            Text += $"{type}{"[]".BrightBlack()}";
            return;
        }
        if (depth >= maxdepth)
        {
            Text += $"{type}{"[".BrightBlack()} {$"{collection.Count} item{(collection.Count == 1 ? "" : "s")}...".BrightBlack()} {"]".BrightBlack()}";
            return;
        }

        Text += $"{type}[";
        using (Text.Indent())
        {
            foreach (var item in collection)
                Text += Deeper(item);
        }
        Text += "]";
    }

    void RenderMembers(ref TextBuilder Text, object value)
    {
        var type = value.GetType();
        var typePrefix = type.IsAnonymousType() ? "" : $"{type.TechnicolorFullName()} ";
        if (depth >= maxdepth)
        {
            Text += $"{typePrefix}{"{ ... }".BrightBlack()}";
            return;
        }

        var members = Members.PropertiesOf(value).Concat(Members.FieldsOf(value)).ToList();
        if (members.Count == 0)
        {
            Text += $"{typePrefix}{"{}".BrightBlack()}";
            return;
        }

        Text += $"{typePrefix}{"{".BrightBlack()}";
        using (Text.Indent())
        {
            if (value is IFormattable)
            {
                Text += new InspectComponent(value.ToString());
                Text += "";
            }
            foreach (var (name, member) in members)
                Text += $"{name.Magenta()}{":".BrightBlack()} {Deeper(member)}";
        }
        Text += "}".BrightBlack();
    }
}

/// What's public on an object. A getter that throws gives its exception as the value.
static class Members
{
    public static IEnumerable<(string Name, object? Value)> PropertiesOf(object value) =>
        value
            .GetType()
            .GetProperties()
            .Where(property => property.GetIndexParameters().Length == 0 && property.GetMethod is { IsStatic: false, IsPublic: true })
            .Select(property => (property.Name, Read(() => property.GetValue(value))));

    public static IEnumerable<(string Name, object? Value)> FieldsOf(object value) =>
        value.GetType().GetFields().Where(field => !field.IsStatic).Select(field => (field.Name, Read(() => field.GetValue(value))));

    static object? Read(Func<object?> read)
    {
        try
        {
            return read();
        }
        catch (Exception error)
        {
            return error.InnerException ?? error;
        }
    }
}
