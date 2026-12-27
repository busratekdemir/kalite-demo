using Microsoft.AspNetCore.Html;
using System.Text.Encodings.Web;

namespace Quality.Web.ViewModels;

public static class PanelIcons
{
    public static HtmlString Icon(string name) => new(
        $"<svg class=\"icon\" aria-hidden=\"true\" viewBox=\"0 0 24 24\"><use href=\"/icons/panel.svg#{HtmlEncoder.Default.Encode(name)}\"></use></svg>");
}
