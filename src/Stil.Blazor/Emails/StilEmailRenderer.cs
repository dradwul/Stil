using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Stil.Blazor.Emails;

/// <summary>
/// Makes an e-mail of a component whose root is a <see cref="StilEmail"/>: its subject, its HTML
/// and a text version. It does not send it. <c>AddStil()</c> registers it, and it needs no web
/// request, so a background service can use it too. Each e-mail is rendered with services of its own (a new
/// scope), so give the component what it shows as parameters.
/// </summary>
public sealed class StilEmailRenderer(IServiceProvider services)
{
    /// <summary>Renders an e-mail.</summary>
    /// <typeparam name="TEmail">The component, with a <see cref="StilEmail"/> as its root.</typeparam>
    /// <param name="parameters">The component's parameters: <c>new() { [nameof(SignInCode.Code)] = code }</c>.</param>
    /// <param name="culture">The language and formats of the reader. The default is the current culture, which in a background service is the server's.</param>
#pragma warning disable RS0027 // The overload takes a Type where this has a type argument, so a call cannot mean both.
    public Task<StilEmailMessage> RenderAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TEmail>(
        Dictionary<string, object?>? parameters = null, CultureInfo? culture = null)
        where TEmail : IComponent =>
        RenderAsync(typeof(TEmail), parameters, culture);
#pragma warning restore RS0027

    /// <summary>Renders an e-mail whose component is known only when the app runs, such as in a list of previews.</summary>
    /// <param name="email">The component, with a <see cref="StilEmail"/> as its root.</param>
    /// <param name="parameters">The component's parameters, or null.</param>
    /// <param name="culture">The language and formats of the reader, or null for the current culture.</param>
    public async Task<StilEmailMessage> RenderAsync(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type email,
        Dictionary<string, object?>? parameters, CultureInfo? culture)
    {
        ArgumentNullException.ThrowIfNull(email);

        await using var scope = services.CreateAsyncScope();
        var loggers = scope.ServiceProvider.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
        await using var renderer = new HtmlRenderer(scope.ServiceProvider, loggers);
        var view = parameters is null ? ParameterView.Empty : ParameterView.FromDictionary(parameters);

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            // Only for this render: an async method gives the caller its own culture back.
            if (culture is not null)
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
            }

            return (await renderer.RenderComponentAsync(email, view)).ToHtmlString();
        });

        return StilEmailHtml.ToMessage(html, email.Name);
    }
}
