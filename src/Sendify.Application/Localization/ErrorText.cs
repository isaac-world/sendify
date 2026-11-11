using System.Globalization;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Sendify.Application;

namespace Sendify.Application.Localization;

public interface IErrorText
{
    string For(string code);
}

public sealed class ErrorText : IErrorText
{
    private readonly IStringLocalizer _localizer;

    public ErrorText()
        : this(CreateLocalizer())
    {
    }

    public ErrorText(IStringLocalizer<DomainErrors> localizer)
        : this((IStringLocalizer)localizer)
    {
    }

    private ErrorText(IStringLocalizer localizer) => _localizer = localizer;

    /// <summary>
    /// Returns the localised sentence for a domain error code.
    /// </summary>
    /// <param name="code">Stable error code such as <c>phone.invalid</c>.</param>
    /// <returns>The sentence for the current UI culture, or the code when no translation exists.</returns>
    public string For(string code) => _localizer[code];

    private static IStringLocalizer CreateLocalizer()
    {
        var factory = new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }),
            NullLoggerFactory.Instance);
        return factory.Create(typeof(DomainErrors));
    }
}
