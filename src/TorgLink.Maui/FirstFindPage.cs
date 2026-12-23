using TorgLink.Localization;

namespace TorgLink.Maui;

public sealed class FirstFindPage : ContentPage
{
    public FirstFindPage()
    {
        Shell.SetNavBarIsVisible(this, false);
        BackgroundColor = TorgLinkTheme.Current.PageBackground;

        var logo = new Image
        {
            Source = "logo_128.png",
            WidthRequest = 88,
            HeightRequest = 88,
            Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Center
        };
        var brand = new Label
        {
            Text = "TorgLink",
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            TextColor = TorgLinkTheme.Current.Accent,
            HorizontalOptions = LayoutOptions.Center
        };
        var title = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };
        title.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
        var hint = new Label
        {
            FontSize = 14,
            HorizontalTextAlignment = TextAlignment.Center
        };
        hint.SetDynamicResource(Label.TextColorProperty, "MutedText");

        var connect = new Button();
        var nearby = new Button { BackgroundColor = Colors.Transparent };
        var later = new Button { BackgroundColor = Colors.Transparent };

        connect.Clicked += async (_, _) =>
        {
            await OpenShellAsync().ConfigureAwait(true);
            var page = MauiProgram.Services.GetRequiredService<MessengerServersPage>();
            if (Shell.Current?.CurrentPage is Page host)
                await host.Navigation.PushAsync(page).ConfigureAwait(true);
        };
        nearby.Clicked += async (_, _) =>
        {
            await OpenShellAsync().ConfigureAwait(true);
            if (Shell.Current is AppShell shell)
                shell.GoToTab(AppShell.TabKind.Contacts);
        };
        later.Clicked += async (_, _) => await OpenShellAsync().ConfigureAwait(true);

        connect.BackgroundColor = TorgLinkTheme.Accent;
        connect.TextColor = TorgLinkTheme.Current.ButtonText;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(28, 48),
                Spacing = 14,
                MaximumWidthRequest = 420,
                HorizontalOptions = LayoutOptions.Center,
                Children = { logo, brand, title, hint, connect, nearby, later }
            }
        };

        Appearing += (_, _) =>
        {
            title.Text = LocalizationUtils.GetStringByKey("first.title");
            hint.Text = LocalizationUtils.GetStringByKey("first.hint");
            connect.Text = LocalizationUtils.GetStringByKey("first.connect_server");
            nearby.Text = LocalizationUtils.GetStringByKey("first.nearby");
            later.Text = LocalizationUtils.GetStringByKey("first.later");
            nearby.TextColor = TorgLinkTheme.Current.TextPrimary;
            later.TextColor = TorgLinkTheme.Current.Accent;
        };
    }

    private static async Task OpenShellAsync()
    {
        Application.Current!.MainPage = MauiProgram.Services.GetRequiredService<AppShell>();
        for (var i = 0; i < 20 && Shell.Current?.CurrentPage == null; i++)
            await Task.Delay(50).ConfigureAwait(true);
    }
}
