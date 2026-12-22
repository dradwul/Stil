using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilDrawingPadTests
{
    private const string ModulePath = "./_content/Stil/stil-drawing.js";

    private static BunitJSModuleInterop SetupModule(BunitContext context)
    {
        var module = context.JSInterop.SetupModule(ModulePath);
        module.SetupVoid("initDrawing", _ => true).SetVoidResult();
        return module;
    }

    private static Task DrawAsync(IRenderedComponent<StilDrawingPad> cut, params double[] points) =>
        cut.InvokeAsync(() => cut.Instance.OnStroke("pen", "text", 4, points, true));

    private static IElement Button(IRenderedComponent<StilDrawingPad> cut, string name) =>
        cut.FindAll("button").Single(b => (b.GetAttribute("aria-label") ?? b.TextContent.Trim()) == name);

    [Fact]
    public async Task AStrokeBecomesTheValue()
    {
        using var context = new BunitContext();
        SetupModule(context);
        StilDrawing? value = null;
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.Label, "Sketch")
            .Add(component => component.ValueChanged, (StilDrawing? v) => value = v));

        Assert.Equal("0 0 800 450", cut.Find(".stil-drawing-svg").GetAttribute("viewBox"));
        Assert.Contains("empty", cut.Find(".stil-drawing-svg").GetAttribute("aria-label"));
        Assert.Equal("Draw here", cut.Find(".stil-drawing-placeholder").TextContent);
        Assert.Equal("Sketch", cut.Find(".stil-drawing").GetAttribute("aria-label"));

        await cut.InvokeAsync(() => cut.Instance.OnStroke("highlighter", "warning", 8, [10, 20, 0.5, 30, 40, 1], true));

        Assert.NotNull(value);
        Assert.Equal((800d, 450d), (value.Width, value.Height));
        var stroke = Assert.IsType<StilDrawingStroke>(value.Shapes.Single());
        Assert.Equal([new StilDrawingPoint(10, 20), new StilDrawingPoint(30, 40, 1)], stroke.Points);
        Assert.Equal(("warning", 8d, true), (stroke.Color, stroke.Size, stroke.Highlighter));
        Assert.Equal(stroke.Id, cut.Find("[data-stil-shape]").GetAttribute("data-stil-shape"));
        Assert.Equal("Drawing area, with a drawing", cut.Find(".stil-drawing-svg").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".stil-drawing-placeholder"));
    }

    [Fact]
    public async Task ALongStrokeComesInParts()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var values = new List<StilDrawing?>();
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.ValueChanged, (StilDrawing? v) => values.Add(v)));

        await cut.InvokeAsync(() => cut.Instance.OnStroke("pen", "text", 4, [1, 1, 0.5], false));
        Assert.Empty(values);
        await cut.InvokeAsync(() => cut.Instance.OnStroke("pen", "text", 4, [2, 2, 0.5], true));
        await DrawAsync(cut, 9, 9, 0.5);

        Assert.Equal(2, values.Count);
        Assert.Equal([2, 1], values[1]!.Shapes.Cast<StilDrawingStroke>().Select(s => s.Points.Count));
    }

    [Fact]
    public async Task UndoRedoAndClear()
    {
        using var context = new BunitContext();
        SetupModule(context);
        StilDrawing? value = null;
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.ValueChanged, (StilDrawing? v) => value = v));
        Assert.True(Button(cut, "Undo").HasAttribute("disabled"));
        Assert.True(Button(cut, "Redo").HasAttribute("disabled"));
        Assert.True(Button(cut, "Clear").HasAttribute("disabled"));

        await DrawAsync(cut, 1, 1, 0.5);
        await DrawAsync(cut, 2, 2, 0.5);
        Button(cut, "Undo").Click();
        Assert.Single(value!.Shapes);
        Button(cut, "Redo").Click();
        Assert.Equal(2, value!.Shapes.Count);

        // Clear is one step, and gives null, so that [Required] works.
        Button(cut, "Clear").Click();
        Assert.Null(value);
        await cut.InvokeAsync(() => cut.Instance.OnUndo());
        Assert.Equal(2, value!.Shapes.Count);
        Assert.Equal(2, cut.FindAll("[data-stil-shape]").Count);
        await cut.InvokeAsync(() => cut.Instance.OnRedo());
        Assert.Null(value);

        // A new stroke leaves nothing to redo.
        await cut.InvokeAsync(() => cut.Instance.OnUndo());
        await DrawAsync(cut, 3, 3, 0.5);
        Assert.True(Button(cut, "Redo").HasAttribute("disabled"));
    }

    [Fact]
    public async Task TheEraserRemovesWholeShapesInOneStep()
    {
        using var context = new BunitContext();
        SetupModule(context);
        StilDrawing? value = null;
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.ValueChanged, (StilDrawing? v) => value = v));
        await DrawAsync(cut, 1, 1, 0.5);
        await DrawAsync(cut, 2, 2, 0.5);
        await DrawAsync(cut, 3, 3, 0.5);
        var ids = value!.Shapes.Select(s => s.Id).ToArray();

        await cut.InvokeAsync(() => cut.Instance.OnErase([ids[0], ids[2], "unknown"]));
        Assert.Equal([ids[1]], value!.Shapes.Select(s => s.Id));

        await cut.InvokeAsync(() => cut.Instance.OnUndo());
        Assert.Equal(ids, value!.Shapes.Select(s => s.Id));
    }

    [Fact]
    public void TheToolsAreReadByTheScript()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var cut = context.Render<StilDrawingPad>();

        string Chosen() => string.Join(' ', new[] { "tool", "color", "size" }.Select(name => cut.Find(".stil-drawing-svg").GetAttribute($"data-stil-{name}")));

        Assert.Equal("pen text 4", Chosen());
        Assert.Equal("true", Button(cut, "Pen").GetAttribute("aria-pressed"));

        // The highlighter starts in yellow and has a color of its own.
        Button(cut, "Highlighter").Click();
        Assert.Equal("highlighter warning 4", Chosen());
        Button(cut, "Green").Click();
        Button(cut, "Thickness 3 of 3").Click();
        Assert.Equal("highlighter success 8", Chosen());
        Button(cut, "Pen").Click();
        Assert.Equal("pen text 8", Chosen());

        // Choosing a color puts the eraser away.
        Button(cut, "Eraser").Click();
        Assert.StartsWith("eraser", Chosen());
        Button(cut, "Red").Click();
        Assert.Equal("pen danger 8", Chosen());
        Assert.Equal("true", Button(cut, "Red").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void OwnColorsAndSizes()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.Colors, [new("#ff0000", "Brand"), new("rebeccapurple", "Purple")])
            .Add(component => component.Sizes, [1.5]));

        Assert.Equal(["Brand", "Purple"], cut.FindAll(".stil-drawing-swatch").Select(s => s.GetAttribute("aria-label")));
        Assert.Equal("#ff0000", cut.Find(".stil-drawing-svg").GetAttribute("data-stil-color"));
        Assert.Equal("1.5", cut.Find(".stil-drawing-svg").GetAttribute("data-stil-size"));
    }

    [Fact]
    public async Task ASavedDrawingIsShownAndHasNothingToUndo()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var saved = new StilDrawing(400, 300, [new StilDrawingStroke([new(1, 2)]) { Id = "a" }]);
        var cut = context.Render<StilDrawingPad>();
        await DrawAsync(cut, 5, 5, 0.5);

        cut.Render(parameters => parameters.Add(component => component.Value, saved));

        Assert.Equal("0 0 400 300", cut.Find(".stil-drawing-svg").GetAttribute("viewBox"));
        Assert.Equal("a", cut.Find("[data-stil-shape]").GetAttribute("data-stil-shape"));
        Assert.True(Button(cut, "Undo").HasAttribute("disabled"));
    }

    [Fact]
    public async Task ADisabledPadDoesNotChange()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var changes = 0;
        var cut = context.Render<StilDrawingPad>(parameters => parameters
            .Add(component => component.Value, new StilDrawing(400, 300, [new StilDrawingStroke([new(1, 2)]) { Id = "a" }]))
            .Add(component => component.ValueChanged, (StilDrawing? _) => changes++)
            .Add(component => component.Disabled, true));

        Assert.True(cut.Find(".stil-drawing-svg").HasAttribute("data-stil-disabled"));
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));

        await DrawAsync(cut, 5, 5, 0.5);
        await cut.InvokeAsync(() => cut.Instance.OnErase(["a"]));
        await cut.InvokeAsync(() => cut.Instance.ClearAsync());

        Assert.Equal(0, changes);
    }

    [Fact]
    public void ARequiredDrawingIsValidated()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var model = new Report();
        var cut = context.Render<EditForm>(parameters => parameters
            .Add(form => form.Model, model)
            .Add<RenderFragment<EditContext>?>(form => form.ChildContent, _ => builder =>
            {
                builder.OpenComponent<DataAnnotationsValidator>(0);
                builder.CloseComponent();
                builder.OpenComponent<StilDrawingPad>(1);
                builder.AddAttribute(2, nameof(StilDrawingPad.Value), model.Sketch);
                builder.AddAttribute(3, nameof(StilDrawingPad.ValueChanged), EventCallback.Factory.Create<StilDrawing?>(this, v => model.Sketch = v));
                builder.AddAttribute(4, nameof(StilDrawingPad.ValueExpression), (System.Linq.Expressions.Expression<Func<StilDrawing?>>)(() => model.Sketch));
                builder.CloseComponent();
            }));

        cut.Find("form").Submit();

        Assert.Equal("Draw where it is.", cut.Find(".stil-field-error").TextContent);
        Assert.True(cut.Find(".stil-drawing").HasAttribute("data-stil-invalid"));
        Assert.Contains(cut.Find(".stil-field-error").Id!, cut.Find(".stil-drawing-svg").GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task FilesComeFromTheScript()
    {
        using var context = new BunitContext();
        var module = SetupModule(context);
        module.Setup<IJSStreamReference>("exportDrawing", call => (string?)call.Arguments[2] == "image/png").SetResult(new FakeStream([1, 2, 3]));
        module.Setup<IJSStreamReference>("exportDrawing", call => (string?)call.Arguments[2] == "image/svg+xml").SetResult(new FakeStream(Encoding.UTF8.GetBytes("<svg/>")));
        var cut = context.Render<StilDrawingPad>();

        Assert.Null(await cut.InvokeAsync(() => cut.Instance.ToPngAsync()));
        Assert.Null(await cut.InvokeAsync(() => cut.Instance.ToSvgAsync()));

        await DrawAsync(cut, 5, 5, 0.5);
        var png = await cut.InvokeAsync(() => cut.Instance.ToPngAsync(scale: 1.5, background: null));

        Assert.Equal(([1, 2, 3], "image/png", 1200, 675), (png!.Bytes, png.ContentType, png.Width, png.Height), new ImageComparer());
        Assert.Equal("<svg/>", await cut.InvokeAsync(() => cut.Instance.ToSvgAsync()));
        Assert.DoesNotContain("<rect", (string)module.Invocations["exportDrawing"][0].Arguments[1]!);
        Assert.Contains("<rect width=\"100%\" height=\"100%\" fill=\"#fff\"/>", (string)module.Invocations["exportDrawing"][1].Arguments[1]!);
    }

    [Fact]
    public void JsonKeepsEverythingAndIsShort()
    {
        var drawing = new StilDrawing(800, 450,
        [
            new StilDrawingStroke([new(1.234, 2), new(3, 4, 0.75)]) { Id = "a", Color = "danger", Size = 2 },
            new StilDrawingStroke([new(5, 6)]) { Id = "b", Color = "#123456", Highlighter = true },
        ]);

        var json = drawing.ToJson();

        Assert.Equal("""{"width":800,"height":450,"shapes":[{"type":"stroke","points":[1.23,2,0.5,3,4,0.75],"size":2,"id":"a","color":"danger"},{"type":"stroke","points":[5,6,0.5],"size":4,"highlighter":true,"id":"b","color":"#123456"}]}""", json);
        Assert.Equal(json, StilDrawing.FromJson(json).ToJson());
        // The same with the default serializer, as in a web API or a database column.
        Assert.Equal(json, JsonSerializer.Deserialize<StilDrawing>(JsonSerializer.Serialize(drawing))!.ToJson());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{"width":0,"height":1,"shapes":[]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[null]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[{"type":"other"}]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[{"type":"stroke","points":[]}]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[{"type":"stroke","points":[1,2]}]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[{"type":"stroke","points":["1",2,3]}]}""")]
    [InlineData("""{"width":1,"height":1,"shapes":[{"type":"stroke"}]}""")]
    public void OtherJsonIsRefused(string json) => Assert.ThrowsAny<JsonException>(() => StilDrawing.FromJson(json));

    [Fact]
    public void JsonMayLeaveThingsOutAndHaveAnyOrder()
    {
        var drawing = StilDrawing.FromJson("""{"shapes":[{"points":[1,2,0.5],"type":"stroke"}],"height":1,"width":1}""");

        var stroke = Assert.IsType<StilDrawingStroke>(drawing.Shapes.Single());
        Assert.Equal((8, "text", 4d, false), (stroke.Id.Length, stroke.Color, stroke.Size, stroke.Highlighter));
    }

    [Fact]
    public void ShapesWithTheSameIdAreToldApart()
    {
        using var context = new BunitContext();
        SetupModule(context);
        var same = new StilDrawingStroke([new(1, 2)]) { Id = "a" };
        var cut = context.Render<StilDrawingPad>(parameters => parameters.Add(component => component.Value, new StilDrawing(10, 10, [same, same])));

        var ids = cut.FindAll("[data-stil-shape]").Select(s => s.GetAttribute("data-stil-shape")).ToList();
        Assert.Equal("a", ids[0]);
        Assert.Equal(2, ids.Distinct().Count());
    }

    [Fact]
    public void SvgFollowsThePressure()
    {
        static string Paths(params StilDrawingPoint[] points) =>
            string.Join(" | ", new StilDrawingStroke(points).Lines().Select(l => $"{l.Path} @{l.Width.ToString(CultureInfo.InvariantCulture)}"));

        Assert.Equal("M1 2h0.01 @4", Paths(new StilDrawingPoint(1, 2)));
        Assert.Equal("M0 0L10 0 @4", Paths(new(0, 0), new(10, 0)));
        Assert.Equal("M0 0Q10 0 15 5L20 10 @4", Paths(new(0, 0), new(10, 0), new(20, 10)));
        // The width changes at the second point, so a new path starts halfway to it.
        Assert.Equal("M0 0L5 0 @4 | M5 0Q10 0 15 0L20 0 @6.5", Paths(new(0, 0), new(10, 0, 1), new(20, 0, 1)));
    }

    [Fact]
    public void SvgOfADrawing()
    {
        var svg = new StilDrawing(800, 450,
        [
            new StilDrawingStroke([new(1, 2)]) { Color = "#123" },
            new StilDrawingStroke([new(1, 2)]) { Color = "warning", Highlighter = true },
        ]).ToSvg("white");

        Assert.StartsWith("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 800 450\"><rect width=\"100%\" height=\"100%\" fill=\"white\"/>", svg);
        Assert.Contains("<path d=\"M1 2h0.01\" fill=\"none\" stroke=\"#123\" stroke-width=\"4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>", svg);
        Assert.Contains("stroke=\"var(--stil-color-warning, #ebc444)\" stroke-width=\"16\" stroke-linecap=\"round\" stroke-linejoin=\"round\" stroke-opacity=\"0.4\"/>", svg);
    }

    [Theory]
    [InlineData("\"/><script>alert(1)</script>")]
    [InlineData("url(https://example.com/x)")]
    [InlineData("red;background:blue")]
    public void AColorThatIsNotOneIsTheTextColor(string color)
    {
        var svg = new StilDrawing(1, 1, [new StilDrawingStroke([new(1, 2)]) { Color = color }]).ToSvg(color);

        Assert.DoesNotContain(color, svg);
        Assert.Contains("stroke=\"var(--stil-color-text, #1f2328)\"", svg);
    }

    [Fact]
    public void NumbersAreInvariant()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
        try
        {
            using var context = new BunitContext();
            SetupModule(context);
            var drawing = new StilDrawing(100.5, 50.5, [new StilDrawingStroke([new(1.5, 2.5)]) { Size = 1.5 }]);
            var cut = context.Render<StilDrawingPad>(parameters => parameters.Add(component => component.Value, drawing).Add(component => component.Sizes, [1.5]));

            Assert.Equal("0 0 100.5 50.5", cut.Find(".stil-drawing-svg").GetAttribute("viewBox"));
            Assert.Equal("1.5", cut.Find(".stil-drawing-svg").GetAttribute("data-stil-size"));
            Assert.Contains("M1.5 2.5h0.01", drawing.ToSvg());
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private sealed class Report
    {
        [Required(ErrorMessage = "Draw where it is.")]
        public StilDrawing? Sketch { get; set; }
    }

    private sealed class ImageComparer : IEqualityComparer<(byte[], string, int, int)>
    {
        public bool Equals((byte[], string, int, int) x, (byte[], string, int, int) y) =>
            x.Item1.SequenceEqual(y.Item1) && (x.Item2, x.Item3, x.Item4) == (y.Item2, y.Item3, y.Item4);

        public int GetHashCode((byte[], string, int, int) value) => value.Item3;
    }

    private sealed class FakeStream(byte[] bytes) : IJSStreamReference
    {
        public long Length => bytes.Length;

        public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new(new MemoryStream(bytes));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
    }
}
