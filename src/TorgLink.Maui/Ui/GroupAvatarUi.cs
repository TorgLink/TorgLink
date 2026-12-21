namespace TorgLink.Maui;

/// <summary>TRL-104: local default avatar used until custom group avatars are available.</summary>
internal static class GroupAvatarUi
{
    public const string DefaultResource = "default_group_avatar.png";

    public static ImageSource DefaultSource => ImageSource.FromFile(DefaultResource);

    public static Image CreateDefaultImage(double size) => new()
    {
        Source = DefaultSource,
        WidthRequest = size,
        HeightRequest = size,
        Aspect = Aspect.AspectFit,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
        InputTransparent = true
    };
}
