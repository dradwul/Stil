using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.JSInterop;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilImageAnnotatorTests
{
    private const string Photo = "images/photo.jpg";

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];

    private readonly BunitJSModuleInterop _module;
    private readonly BunitContext _context = new();
    private StilDrawing? _value;
    private string? _source;

    public StilImageAnnotatorTests()
    {
        _module = _context.JSInterop.SetupModule("./_content/Stil/stil-drawing.js");
        _module.SetupVoid("initDrawing", _ => true).SetVoidResult();
        _module.Setup<object?>("markShape", _ => true).SetResult(null);
        _module.Setup<object?>("focusText", _ => true).SetResult(null);
        _module.Setup<double[]?>("pictureSize", _ => true).SetResult([1600, 1200]);
        var stil = _context.JSInterop.SetupModule("./_content/Stil/stil.js");
        stil.SetupVoid("initCropper", _ => true).SetVoidResult();
        stil.Setup<double[]?>("cropArea", _ => true).SetResult([399.6, 300.2, 800.4, 600.1]);
    }

    private IRenderedComponent<StilImageAnnotator> Render(StilDrawing? value = null, string? source = Photo) =>
        _context.Render<StilImageAnnotator>(parameters => parameters
            .Add(component => component.Source, source)
            .Add(component => component.SourceChanged, (string? s) => _source = s)
            .Add(component => component.Value, value)
            .Add(component => component.ValueChanged, (StilDrawing? v) => _value = v));

    private static Task DrawAsync(IRenderedComponent<StilImageAnnotator> cut, string tool, params double[] points) =>
        cut.InvokeAsync(() => cut.Instance.OnDraw(tool, "danger", 8, points, true));

    private static IElement Button(IRenderedComponent<StilImageAnnotator> cut, string name) =>
        cut.FindAll("button").Single(b => (b.GetAttribute("aria-label") ?? b.TextContent.Trim()) == name);

    [Fact]
    public void TheDrawingHasTheSizeOfTheImage()
    {
        var cut = Render();

        var svg = cut.Find(".stil-drawing-svg");
        Assert.Equal("0 0 1600 1200", svg.GetAttribute("viewBox"));
        Assert.Equal(Photo, cut.Find("image").GetAttribute("href"));
        Assert.Equal("arrow", svg.GetAttribute("data-stil-tool"));
        // Twice as wide as 800, so the lines are twice as thick to look the same.
        Assert.Equal("8", svg.GetAttribute("data-stil-size"));
        Assert.Equal("Image", svg.GetAttribute("aria-label"));
        Assert.False(svg.HasAttribute("data-stil-disabled"));
    }

    [Fact]
    public async Task EachToolMakesItsShape()
    {
        var cut = Render();

        await DrawAsync(cut, "arrow", 10, 20, 0.5, 110, 120, 0.5);
        await DrawAsync(cut, "rectangle", 300, 200, 0.5, 100, 50, 0.5);
        await DrawAsync(cut, "ellipse", 100, 50, 0.5, 300, 200, 0.5);
        await DrawAsync(cut, "marker", 40, 50, 0.5);
        await DrawAsync(cut, "marker", 60, 70, 0.5);
        await DrawAsync(cut, "highlighter", 1, 2, 0.5, 30, 40, 0.5);

        StilDrawingShape Like(StilDrawingShape shape, int index) => shape with { Id = _value!.Shapes[index].Id, Color = "danger", Size = 8 };
        Assert.Equal(Like(new StilDrawingArrow(10, 20, 110, 120), 0), _value!.Shapes[0]);
        Assert.Equal(Like(new StilDrawingRectangle(100, 50, 200, 150), 1), _value.Shapes[1]);
        Assert.Equal(Like(new StilDrawingEllipse(100, 50, 200, 150), 2), _value.Shapes[2]);
        Assert.Equal([1, 2], _value.Shapes.OfType<StilDrawingMarker>().Select(m => m.Number));
        Assert.True(Assert.IsType<StilDrawingStroke>(_value.Shapes[5]).Highlighter);
        Assert.Equal((1600d, 1200d), (_value.Width, _value.Height));
        Assert.Equal("Image, marks on it: 6", cut.Find(".stil-drawing-svg").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task ATextIsPlacedThenWritten()
    {
        var cut = Render();
        Button(cut, "Text").Click();

        await DrawAsync(cut, "text", 40, 50, 0.5);

        // It is chosen, its field has focus, and the next click does not place another text.
        Assert.Equal("select", cut.Find(".stil-drawing-svg").GetAttribute("data-stil-tool"));
        Assert.Single(_module.Invocations["focusText"]);
        cut.Find("textarea").Input("Sc");
        cut.Find("textarea").Input("Scratch");
        Assert.Equal("Scratch", Assert.IsType<StilDrawingText>(_value!.Shapes.Single()).Text);
        Assert.Equal("Scratch", cut.Find("textarea").GetAttribute("value"));

        // Placing and writing is one step.
        Button(cut, "Undo").Click();
        Assert.Null(_value);
        Button(cut, "Redo").Click();
        Assert.Equal("Scratch", Assert.IsType<StilDrawingText>(_value!.Shapes.Single()).Text);
    }

    [Fact]
    public async Task ATextThatIsEmptiedIsRemoved()
    {
        var cut = Render();
        await DrawAsync(cut, "text", 40, 50, 0.5);

        cut.Find("textarea").Input("");
        Assert.Single(_value!.Shapes);
        cut.Find("textarea").Change("");

        Assert.Null(_value);
        Assert.Empty(cut.FindAll("textarea"));
    }

    [Fact]
    public async Task AShapeIsChosenMovedChangedAndDeleted()
    {
        var saved = new StilDrawing(1600, 1200, [new StilDrawingRectangle(100, 50, 200, 150) { Id = "a" }, new StilDrawingMarker(5, 5, 1) { Id = "b" }]);
        var cut = Render(saved);
        Assert.True(Button(cut, "Delete").HasAttribute("disabled"));

        await cut.InvokeAsync(() => cut.Instance.OnSelect("a"));
        Assert.Equal("a", _module.Invocations["markShape"][^1].Arguments[1]);
        await cut.InvokeAsync(() => cut.Instance.OnMove("a", 10.1, -20));
        Assert.Equal((110.1, 30d), (((StilDrawingRectangle)_value!.Shapes[0]).X, ((StilDrawingRectangle)_value.Shapes[0]).Y));

        Button(cut, "Green").Click();
        Button(cut, "Thickness 3 of 3").Click();
        Assert.Equal(("success", 16d), (_value.Shapes[0].Color, _value.Shapes[0].Size));
        Assert.Equal("true", Button(cut, "Green").GetAttribute("aria-pressed"));

        await cut.InvokeAsync(() => cut.Instance.OnDelete());
        Assert.Equal(["b"], _value!.Shapes.Select(s => s.Id));
        Assert.Null(_module.Invocations["markShape"][^1].Arguments[1]);

        // Nothing is chosen, so nothing more goes.
        await cut.InvokeAsync(() => cut.Instance.OnDelete());
        Assert.Single(_value.Shapes);
        Button(cut, "Undo").Click();
        Assert.Equal(["a", "b"], _value.Shapes.Select(s => s.Id));
    }

    [Fact]
    public void CropMovesTheShapesAndCanBeUndone()
    {
        _module.Setup<IJSStreamReference>("cropPicture", _ => true).SetResult(new FakeStream(Jpeg));
        // Saved for a copy half as large as the image.
        var cut = Render(new StilDrawing(800, 600, [new StilDrawingMarker(300, 250, 1) { Id = "in" }, new StilDrawingArrow(0, 0, 50, 50) { Id = "out" }]));
        Assert.Equal("0 0 800 600", cut.Find(".stil-drawing-svg").GetAttribute("viewBox"));

        Button(cut, "Crop").Click();
        Assert.True(cut.Find(".stil-drawing-image").HasAttribute("hidden"));
        Assert.Contains("1.333", cut.Find(".stil-cropper").GetAttribute("style"));
        Button(cut, "1:1").Click();
        Assert.Contains("ratio: 1", cut.Find(".stil-cropper").GetAttribute("style"));
        Button(cut, "Crop").Click();

        Assert.Equal([400d, 300d, 800d, 600d], _module.Invocations["cropPicture"].Single().Arguments.Skip(1).Cast<double>());
        Assert.Equal("data:image/jpeg;base64,/9j/", _source);
        Assert.Equal((400d, 300d), (_value!.Width, _value.Height));
        var marker = Assert.IsType<StilDrawingMarker>(_value.Shapes.Single());
        Assert.Equal((100d, 100d), (marker.X, marker.Y));
        Assert.False(cut.Find(".stil-drawing-image").HasAttribute("hidden"));

        Button(cut, "Undo").Click();
        Assert.Equal(Photo, _source);
        Assert.Equal((800d, 2), (_value.Width, _value.Shapes.Count));
    }

    [Fact]
    public void CropCanBeCancelledOrLeftOut()
    {
        var cut = Render();
        Button(cut, "Crop").Click();
        Button(cut, "Cancel").Click();

        Assert.Empty(cut.FindAll(".stil-cropper"));
        Assert.Null(_source);

        cut.Render(parameters => parameters.Add(component => component.AllowCrop, false));
        Assert.DoesNotContain(cut.FindAll("button"), b => b.GetAttribute("aria-label") == "Crop");
    }

    [Fact]
    public async Task AnotherImageHasNothingToUndo()
    {
        var cut = Render();
        await DrawAsync(cut, "marker", 40, 50, 0.5);
        _module.Setup<double[]?>("pictureSize", _ => true).SetResult([400, 300]);

        cut.Render(parameters => parameters.Add(component => component.Source, "images/other.png").Add(component => component.Value, null));

        Assert.Equal("0 0 400 300", cut.Find(".stil-drawing-svg").GetAttribute("viewBox"));
        Assert.True(Button(cut, "Undo").HasAttribute("disabled"));
        Assert.Empty(cut.FindAll("[data-stil-shape]"));
    }

    [Fact]
    public async Task WithoutAnImageNothingCanBeDrawn()
    {
        var cut = Render(source: null);

        Assert.Equal("No image yet", cut.Find(".stil-drawing-placeholder").TextContent);
        Assert.All(cut.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
        await DrawAsync(cut, "marker", 40, 50, 0.5);
        Assert.Null(_value);
        Assert.Null(await cut.InvokeAsync(() => cut.Instance.ToImageAsync()));
    }

    [Fact]
    public void AnImageThatCannotBeShownSaysSo()
    {
        _module.Setup<double[]?>("pictureSize", _ => true).SetResult(null);

        var cut = Render();

        Assert.Equal("The image could not be shown.", cut.Find("[role=alert]").TextContent);
        Assert.True(cut.Find(".stil-drawing-svg").HasAttribute("data-stil-disabled"));
    }

    [Fact]
    public async Task TheFinishedImageIsAsLargeAsTheImageOrSmaller()
    {
        _module.Setup<IJSStreamReference>("exportDrawing", _ => true).SetResult(new FakeStream(Jpeg));
        var cut = Render(new StilDrawing(800, 600, [new StilDrawingMarker(1, 1, 1)]));

        var image = await cut.InvokeAsync(() => cut.Instance.ToImageAsync(type: "image/jpeg"));
        Assert.Equal((1600, 1200, "image/jpeg"), (image!.Width, image.Height, image.ContentType));
        image = await cut.InvokeAsync(() => cut.Instance.ToImageAsync(maxWidth: 400));
        Assert.Equal((400, 300), (image!.Width, image.Height));

        var arguments = _module.Invocations["exportDrawing"].Select(i => i.Arguments).ToList();
        Assert.Equal(["image/jpeg", 2d, 0.9], arguments[0].Skip(2));
        Assert.Equal(["image/png", 0.5, 0.9], arguments[1].Skip(2));
    }

    [Fact]
    public void TheShapesAsJson()
    {
        var drawing = new StilDrawing(1600, 1200,
        [
            new StilDrawingArrow(0, 1, 2, 3) { Id = "a" }, new StilDrawingRectangle(1, 2, 3, 4) { Id = "b" }, new StilDrawingEllipse(1, 2, 3, 4) { Id = "c" },
            new StilDrawingText(1, 2, "Å\nb") { Id = "d", Size = 8 }, new StilDrawingMarker(1, 2, 3) { Id = "e", Color = "white" },
        ]);

        var json = drawing.ToJson();

        Assert.Contains("""{"type":"marker","x":1,"y":2,"number":3,"id":"e","color":"white","size":4}""", json);
        Assert.Equal(drawing.Shapes, StilDrawing.FromJson(json).Shapes);
        Assert.Throws<JsonException>(() => StilDrawing.FromJson("""{"width":1,"height":1,"shapes":[{"type":"text","x":1}]}"""));
        Assert.Throws<JsonException>(() => StilDrawing.FromJson("""{"width":1,"height":1,"shapes":[{"type":"rectangle","width":-1}]}"""));
    }

    [Fact]
    public void TheShapesAsSvg()
    {
        static string Svg(StilDrawingShape shape) => new StilDrawing(10, 10, [shape with { Color = "#123" }]).ToSvg();

        var arrow = Svg(new StilDrawingArrow(0, 0, 100, 0));
        // A light edge beneath, then the arrow.
        Assert.Contains("L100 0M82.45 -9.59L100 0L82.45 9.59\" fill=\"none\" stroke=\"#fff\" stroke-width=\"8\"", arrow);
        Assert.Contains("stroke=\"#123\" stroke-width=\"4\"", arrow);
        Assert.Contains("d=\"M1 2h3v4h-3z\"", Svg(new StilDrawingRectangle(1, 2, 3, 4)));
        Assert.Contains("d=\"M1 4a1.5 2 0 1 0 3 0a1.5 2 0 1 0 -3 0z\"", Svg(new StilDrawingEllipse(1, 2, 3, 4)));
        Assert.Contains(">12</text>", Svg(new StilDrawingMarker(1, 2, 12)));

        var text = Svg(new StilDrawingText(1, 2, "<b> & \u0001\r\n\nend"));
        Assert.Contains(">&lt;b&gt; &amp; </tspan>", text);
        Assert.Contains("dy=\"30\">&#160;</tspan>", text);
        Assert.Contains("dy=\"30\">end</tspan>", text);
        System.Xml.Linq.XDocument.Parse(text);

        // White has a dark edge instead.
        Assert.Contains("stroke=\"#1f2328\"", new StilDrawing(10, 10, [new StilDrawingArrow(0, 0, 9, 9) { Color = "white" }]).ToSvg());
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
