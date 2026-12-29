namespace AwA.Arc.EclipseToggle;

/// <summary>Registration helper for <c>AwA.Arc.EclipseToggle</c> controls and stylesheet tokens.</summary>
public static class ArcEclipseToggleControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcTheme.Register();
        ArcEclipseToggleTailwind.Register();
    }
}
