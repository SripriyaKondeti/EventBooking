namespace EventBooking.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        RegisterRoutes();
    }

    /// <summary>
    /// Routes for pages pushed on top of the tabs (for example event details).
    /// Register each as: Routing.RegisterRoute(AppRoutes.X, typeof(XPage));
    /// </summary>
    private static void RegisterRoutes()
    {
    }
}
