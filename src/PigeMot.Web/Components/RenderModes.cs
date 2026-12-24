using Microsoft.AspNetCore.Components.Web;

namespace PigeMot.Web.Components;

public static class RenderModes
{
    /// <summary>
    /// Interactive without a first static render. That render would load everything twice, and
    /// the page would show its content, go blank, then show it again.
    /// </summary>
    public static InteractiveServerRenderMode ConnectedOnly { get; } = new(prerender: false);
}
