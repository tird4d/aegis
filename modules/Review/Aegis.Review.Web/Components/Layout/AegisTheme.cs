using MudBlazor;

namespace Aegis.Review.Web.Components.Layout;

// Colors and fonts of all MudBlazor components, in one place (like the theme of Tailwind).
// System fonts only: no request to a font server, so no visitor data goes to a third party.
public static class AegisTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1f4e8c",
            Secondary = "#566275",   // quiet text; the default is pink
            AppbarBackground = "#173b6b",
            Background = "#f1f4f8",
            TextPrimary = "#1b2534",
            TextSecondary = "#566275",
            Success = "#17613d",
            Warning = "#8a4100",
            Error = "#9b2117",
            LinesDefault = "#dce2ea",
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "8px" },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = ["system-ui", "Segoe UI", "sans-serif"], FontSize = "0.95rem" },
            H4 = new H4Typography { FontSize = "1.75rem", FontWeight = "700" },
            H5 = new H5Typography { FontSize = "1.35rem", FontWeight = "700" },
            H6 = new H6Typography { FontSize = "1.1rem", FontWeight = "700" },
            Button = new ButtonTypography { TextTransform = "none", FontWeight = "600" },
        },
    };
}
