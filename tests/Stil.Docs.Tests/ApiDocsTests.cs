using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using IComponent = Microsoft.AspNetCore.Components.IComponent;
using Stil.Blazor.Components;

namespace Stil.Docs.Tests;

/// <summary>Stil.Mcp and llms.txt are made from the docs, so what the docs lack, an assistant does not know.</summary>
public sealed partial class ApiDocsTests
{
    private static readonly Assembly[] Libraries =
    [
        typeof(StilButton).Assembly,
        typeof(Charts.StilLineChart<>).Assembly,
        typeof(Maps.StilMap).Assembly,
        typeof(Markdown.StilMarkdown).Assembly,
        typeof(RichText.StilRichTextEditor).Assembly,
    ];

    // It has no parameters; the Dialogs page shows where to put it.
    private static readonly string[] WithoutTable = [nameof(StilDialogHost)];

    private static IEnumerable<Type> Components => Libraries
        .SelectMany(library => library.GetExportedTypes())
        .Where(type => !type.IsAbstract && typeof(IComponent).IsAssignableFrom(type)
            // Public only because Blazor must create it.
            && type.GetCustomAttribute<EditorBrowsableAttribute>()?.State != EditorBrowsableState.Never);

    private static string NameOf(Type type) => type.Name.Split('`')[0];

    [GeneratedRegex(@"<ApiTable\b[^>]*\bType=""typeof\((\w+)")]
    private static partial Regex ApiTable();

    [Fact]
    public void Every_public_component_has_an_API_table_in_the_docs()
    {
        var assembly = typeof(ApiDocsTests).Assembly;
        var documented = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith("Pages/", StringComparison.Ordinal))
            .SelectMany(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                return ApiTable().Matches(reader.ReadToEnd()).Select(match => match.Groups[1].Value);
            })
            .ToHashSet();
        Assert.Contains("StilButton", documented);

        var missing = Components.Select(NameOf).Where(name => !documented.Contains(name)).Order(StringComparer.Ordinal).ToList();

        Assert.True(missing.SequenceEqual(WithoutTable), "No API table: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_parameter_and_method_has_a_description()
    {
        var bare = Components.SelectMany(type => ApiDocs.Parameters(type).Where(p => string.IsNullOrEmpty(p.Description)).Select(p => $"{NameOf(type)}.{p.Name}")
            .Concat(ApiDocs.Methods(type).Where(m => string.IsNullOrEmpty(m.Description)).Select(m => $"{NameOf(type)}.{m.Signature}")));

        Assert.True(!bare.Any(), string.Join("\n", bare));
    }

    [Fact]
    public void Methods_are_those_an_app_can_call()
    {
        var annotator = ApiDocs.Methods(typeof(StilImageAnnotator));

        var export = Assert.Single(annotator, m => m.Signature == "ToImageAsync(int? maxWidth = null, string type = \"image/png\", double quality = 0.9)");
        Assert.Equal("Task<StilImageData?>", export.Returns);
        Assert.StartsWith("The image with everything on it", export.Description);
        Assert.Contains(" maxWidth: The most pixels it is wide.", export.Description);
        // From its base class.
        Assert.Contains(annotator, m => m.Signature == "UndoAsync()");
        // The script's, and Blazor's.
        Assert.DoesNotContain(annotator, m => m.Signature.StartsWith("On", StringComparison.Ordinal) || m.Signature.StartsWith("SetParameters", StringComparison.Ordinal));

        Assert.Empty(ApiDocs.Methods(typeof(StilButton)));
        Assert.Contains(ApiDocs.Methods(typeof(StilDataGrid<>)), m => m is { Signature: "AddRowAsync(TItem item)", Returns: "Task<bool>" });
    }
}
