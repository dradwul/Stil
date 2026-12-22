using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Stil.Docs;

/// <summary>A component parameter, for the API tables.</summary>
public sealed record ApiParameter(string Name, string Type, string? Default, string? Description, bool Required);

/// <summary>A method to call on a component through <c>@ref</c>, for the API tables: <c>ToPngAsync(double scale = 2)</c>.</summary>
public sealed record ApiMethod(string Signature, string Returns, string? Description);

/// <summary>
/// Lists a component's parameters and methods with reflection, and their descriptions from the libraries' XML
/// documentation (embedded at build time), so the API tables never drift from the code.
/// </summary>
public static partial class ApiDocs
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<ApiParameter>> Cache = new();
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<ApiMethod>> MethodCache = new();
    private static readonly Lazy<Dictionary<string, string>> Summaries = new(LoadSummaries);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    public static IReadOnlyList<ApiParameter> Parameters(Type component) => Cache.GetOrAdd(component, Read);

    /// <summary>
    /// The methods an app can call on a component, its base classes' too. Not those that only Stil's
    /// scripts or Blazor call.
    /// </summary>
    public static IReadOnlyList<ApiMethod> Methods(Type component) => MethodCache.GetOrAdd(component, type =>
        [.. type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => !m.IsSpecialName && m.Name is not ("Dispose" or "DisposeAsync")
                && m.GetBaseDefinition().DeclaringType!.Assembly.GetName().Name!.StartsWith("Stil.", StringComparison.Ordinal)
                && m.GetCustomAttribute<JSInvokableAttribute>() is null
                && m.GetCustomAttribute<EditorBrowsableAttribute>()?.State != EditorBrowsableState.Never)
            .OrderBy(m => m.Name, StringComparer.Ordinal)
            .Select(m => new ApiMethod(Signature(m), Returns(m), MethodSummary(m)))]);

    /// <summary>A method's name and parameters as C# writes them.</summary>
    public static string Signature(MethodInfo method) =>
        $"{method.Name}({string.Join(", ", method.GetParameters().Select(p => $"{NameOf(p.ParameterType, new NullabilityInfoContext().Create(p))} {p.Name}{(p.HasDefaultValue ? $" = {DefaultOf(p)}" : "")}"))})";

    /// <summary>What a method returns, such as <c>Task&lt;StilImageData?&gt;</c>.</summary>
    public static string Returns(MethodInfo method) => NameOf(method.ReturnType, new NullabilityInfoContext().Create(method.ReturnParameter));

    /// <summary>A method's summary, and what its parameters are.</summary>
    public static string? MethodSummary(MethodInfo method)
    {
        // The documentation of a generic type's method is written with its type parameters.
        if (method.DeclaringType is { IsGenericType: true, IsGenericTypeDefinition: false } type)
        {
            method = (MethodInfo)type.GetGenericTypeDefinition().GetMemberWithSameMetadataDefinitionAs(method);
        }

        var parameters = method.GetParameters();
        var generic = method.IsGenericMethodDefinition ? $"``{method.GetGenericArguments().Length}" : "";
        var id = $"M:{DocId(method.DeclaringType!)}.{method.Name}{generic}";
        return MemberSummary(parameters.Length == 0 ? id : $"{id}({string.Join(",", parameters.Select(p => DocId(p.ParameterType)))})");
    }

    /// <summary>The summary of a member by its documentation id, such as <c>F:Stil.Blazor.StilVariant.Primary</c>.</summary>
    public static string? MemberSummary(string id) => Summaries.Value.TryGetValue(id, out var text) ? text : null;

    /// <summary>The summary of a type, if it has one.</summary>
    public static string? TypeSummary(Type type) =>
        MemberSummary($"T:{(type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName?.Replace('+', '.')}");

    private static IReadOnlyList<ApiParameter> Read(Type component)
    {
        var instance = TryCreate(component);
        return component.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<ParameterAttribute>() is { CaptureUnmatchedValues: false })
            .Select(p => new ApiParameter(
                p.Name,
                FriendlyName(p.PropertyType, p),
                DefaultOf(p, instance),
                Summary(p),
                p.GetCustomAttribute<EditorRequiredAttribute>() is not null))
            .ToList();
    }

    // Generic components are created with object (or a constraint-free type) to read defaults.
    private static object? TryCreate(Type component)
    {
        try
        {
            var type = component.IsGenericTypeDefinition
                ? component.MakeGenericType(component.GetGenericArguments().Select(_ => typeof(object)).ToArray())
                : component;
            return Activator.CreateInstance(type);
        }
        catch (Exception ex) when (ex is ArgumentException or MissingMethodException or TargetInvocationException or NotSupportedException)
        {
            return null;
        }
    }

    private static string? DefaultOf(PropertyInfo property, object? instance)
    {
        if (instance is null)
        {
            return null;
        }

        object? value;
        try
        {
            value = instance.GetType().GetProperty(property.Name)?.GetValue(instance);
        }
        catch (TargetInvocationException)
        {
            return null;
        }

        return value switch
        {
            null => null,
            bool b => b ? "true" : null,
            string s when s.Length == 0 => null,
            string s => $"\"{s}\"",
            Enum e => $"{e.GetType().Name}.{e}",
            int or long or float or double or decimal when Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture) == 0 => null,
            IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private static string? Summary(PropertyInfo property)
    {
        var declaring = property.DeclaringType!;
        if (declaring.IsGenericType)
        {
            declaring = declaring.GetGenericTypeDefinition();
        }

        return Summaries.Value.TryGetValue($"P:{declaring.FullName}.{property.Name}", out var text) ? text : null;
    }

    private static Dictionary<string, string> LoadSummaries()
    {
        var summaries = new Dictionary<string, string>(StringComparer.Ordinal);
        var assembly = typeof(ApiDocs).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Docs/", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            var document = XDocument.Load(stream);
            foreach (var member in document.Descendants("member"))
            {
                var summary = member.Element("summary");
                if (member.Attribute("name")?.Value is { } id && summary is not null)
                {
                    // For a method, what each parameter is follows: "The image. maxWidth: The most pixels it is wide."
                    summaries[id] = string.Join(" ", member.Elements("param").Where(_ => id.StartsWith("M:", StringComparison.Ordinal))
                        .Select(p => $"{p.Attribute("name")?.Value}: {Text(p)}").Prepend(Text(summary)));
                }
            }
        }

        return summaries;
    }

    // Flattens <c>, <see cref> and line breaks into plain text.
    private static string Text(XElement element)
    {
        var text = new StringBuilder();
        foreach (var node in element.Nodes())
        {
            text.Append(node switch
            {
                XText t => t.Value,
                XElement { Name.LocalName: "see" } see => see.Attribute("cref")?.Value.Split('.', ':').Last()
                    ?? see.Attribute("langword")?.Value ?? see.Value,
                XElement { Name.LocalName: "paramref" or "typeparamref" } reference => reference.Attribute("name")?.Value ?? "",
                XElement e => e.Value,
                _ => "",
            });
        }

        return Whitespace().Replace(text.ToString(), " ").Trim();
    }

    /// <summary>A C#-like type name, for example <c>EventCallback&lt;bool&gt;</c> or <c>string?</c>.</summary>
    public static string FriendlyName(Type type, PropertyInfo? property = null)
    {
        var nullable = Nullable.GetUnderlyingType(type);
        if (nullable is not null)
        {
            return FriendlyName(nullable) + "?";
        }

        var name = type switch
        {
            _ when type == typeof(string) => "string",
            _ when type == typeof(bool) => "bool",
            _ when type == typeof(int) => "int",
            _ when type == typeof(long) => "long",
            _ when type == typeof(float) => "float",
            _ when type == typeof(double) => "double",
            _ when type == typeof(decimal) => "decimal",
            _ when type == typeof(object) => "object",
            _ when type == typeof(void) => "void",
            _ when type.IsGenericParameter => type.Name,
            _ when type.IsArray => FriendlyName(type.GetElementType()!) + "[]",
            _ when type.IsGenericType => $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(t => FriendlyName(t)))}>",
            _ => type.Name,
        };

        if (property is not null && !type.IsValueType && type != typeof(RenderFragment) && !type.IsGenericType
            && new NullabilityInfoContext().Create(property).ReadState == NullabilityState.Nullable)
        {
            name += "?";
        }

        return name;
    }

    // With the question marks of its type arguments too: Task<StilImageData?>.
    private static string NameOf(Type type, NullabilityInfo info)
    {
        var name = type.IsGenericType && Nullable.GetUnderlyingType(type) is null
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Zip(info.GenericTypeArguments, NameOf))}>"
            : FriendlyName(type);
        // A type parameter reads as nullable, whatever it is.
        return !type.IsValueType && !type.IsGenericParameter && info.ReadState == NullabilityState.Nullable ? name + "?" : name;
    }

    /// <summary>A type as XML documentation ids write it: <c>Stil.Blazor.StilTheme</c>, <c>System.Nullable{System.TimeSpan}</c>.</summary>
    public static string DocId(Type type)
    {
        if (type.IsByRef)
        {
            return DocId(type.GetElementType()!) + "@";
        }

        if (type.IsArray)
        {
            return DocId(type.GetElementType()!) + "[]";
        }

        if (type.IsGenericParameter)
        {
            return (type.DeclaringMethod is null ? "`" : "``") + type.GenericParameterPosition;
        }

        var name = $"{(type.DeclaringType is { } outer ? DocId(outer) : type.Namespace)}.{type.Name.Split('`')[0]}";
        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            return $"{name}{{{string.Join(",", type.GetGenericArguments().Select(DocId))}}}";
        }

        return type.IsGenericTypeDefinition ? $"{name}`{type.GetGenericArguments().Length - (type.DeclaringType?.GetGenericArguments().Length ?? 0)}" : name;
    }

    // A parameter's default value as C# writes it.
    private static string DefaultOf(ParameterInfo parameter) => parameter.DefaultValue switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => $"\"{s}\"",
        Enum e => $"{e.GetType().Name}.{e}",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => "default",
    };
}
