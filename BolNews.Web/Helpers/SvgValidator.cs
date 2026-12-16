using System.Xml;
using System.Xml.Linq;

namespace BolNews.Web.Helpers;

/// <summary>
/// Accepts only plain, static SVG artwork for logos and favicons. An SVG can carry scripts and outside references, and it runs
/// with the site's permissions when opened directly, so anything beyond shapes, text, gradients and embedded raster images is rejected.
/// </summary>
public static class SvgValidator
{
    private static readonly HashSet<string> ForbiddenElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "foreignObject", "iframe", "object", "embed", "audio", "video", "handler", "listener", "animate", "animateMotion", "animateTransform", "set", "a"
    };

    public static bool IsValid(Stream stream, out string error)
    {
        error = "The SVG file is not valid.";
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 2_000_000,
                MaxCharactersFromEntities = 0
            };
            using var reader = XmlReader.Create(stream, settings);
            var doc = XDocument.Load(reader);
            if (doc.Root is null || !string.Equals(doc.Root.Name.LocalName, "svg", StringComparison.OrdinalIgnoreCase))
            {
                error = "The file is not an SVG image.";
                return false;
            }

            foreach (var element in doc.Root.DescendantsAndSelf())
            {
                var name = element.Name.LocalName;
                if (ForbiddenElements.Contains(name))
                {
                    error = $"The SVG contains <{name}>, which is not allowed. Export a plain SVG without scripts, links or animation.";
                    return false;
                }
                if (name.Equals("style", StringComparison.OrdinalIgnoreCase) && !IsSafeCss(element.Value))
                {
                    error = "The SVG's style section loads outside content, which is not allowed.";
                    return false;
                }
                foreach (var attribute in element.Attributes())
                {
                    var attrName = attribute.Name.LocalName;
                    var value = attribute.Value.Trim();
                    if (attrName.StartsWith("on", StringComparison.OrdinalIgnoreCase))
                    {
                        error = "The SVG contains event handlers (such as onclick), which are not allowed.";
                        return false;
                    }
                    if (attrName.Equals("href", StringComparison.OrdinalIgnoreCase) && !IsSafeReference(value))
                    {
                        error = "The SVG refers to outside content or scripts, which is not allowed. Only embedded images are accepted.";
                        return false;
                    }
                    if (attrName.Equals("style", StringComparison.OrdinalIgnoreCase) && !IsSafeCss(value))
                    {
                        error = "The SVG's styles load outside content, which is not allowed.";
                        return false;
                    }
                    if (value.Contains("javascript:", StringComparison.OrdinalIgnoreCase))
                    {
                        error = "The SVG contains script links, which are not allowed.";
                        return false;
                    }
                }
            }
            return true;
        }
        catch (XmlException)
        {
            error = "The SVG file is damaged or is not valid XML. Re-export it from your design tool.";
            return false;
        }
    }

    /// <summary>Internal references (#id) and embedded raster images only.</summary>
    private static bool IsSafeReference(string value) =>
        value.StartsWith('#') ||
        value.StartsWith("data:image/png", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("data:image/jpeg", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("data:image/webp", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("data:image/gif", StringComparison.OrdinalIgnoreCase);

    private static bool IsSafeCss(string css)
    {
        if (css.Contains("@import", StringComparison.OrdinalIgnoreCase) || css.Contains("expression(", StringComparison.OrdinalIgnoreCase) || css.Contains("javascript:", StringComparison.OrdinalIgnoreCase))
            return false;
        var index = 0;
        while ((index = css.IndexOf("url(", index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            index += 4;
            var rest = css[index..].TrimStart(' ', '\'', '"');
            if (!rest.StartsWith('#')) return false;
        }
        return true;
    }
}
