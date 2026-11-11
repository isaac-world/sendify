using System.Globalization;
using System.Xml.Linq;

using Sendify.Application.Localization;
using Sendify.Domain.Common;

namespace Sendify.Application.Tests;

public class LocalizationTests
{
    [Fact]
    public void ErrorText_WhenCultureIsEnglish_ReturnsTheNeutralSentence()
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        try
        {
            var text = new ErrorText().For(ErrorCodes.PhoneInvalid);
            text.Should().Be("Phone number is not valid.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void ResourceFiles_ContainEveryLocalizedCode()
    {
        var directory = FindResourcesDirectory();
        foreach (var fileName in new[] { "DomainErrors.resx", "DomainErrors.az.resx", "DomainErrors.ru.resx" })
        {
            var document = XDocument.Load(Path.Combine(directory, fileName));
            var names = document.Descendants("data").Select(element => (string)element.Attribute("name")!).ToList();
            names.Should().BeEquivalentTo(ErrorCodes.Localized);
            names.Should().OnlyHaveUniqueItems();
        }
    }

    private static string FindResourcesDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "src", "Sendify.Application", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Sendify.Application Resources directory was not found.");
    }
}
