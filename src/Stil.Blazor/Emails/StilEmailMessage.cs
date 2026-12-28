namespace Stil.Blazor.Emails;

/// <summary>A finished e-mail, for the app to send: what <see cref="StilEmailRenderer"/> makes of a component.</summary>
/// <param name="Subject">The subject, on one line.</param>
/// <param name="Html">The whole HTML document.</param>
/// <param name="Text">The same e-mail as plain text, with the address of each link.</param>
public sealed record StilEmailMessage(string Subject, string Html, string Text);
