using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia.Views;

public partial class ChatsView : UserControl
{
    public ChatsView()
    {
        InitializeComponent();
    }

    private void OnChatDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is ChatsViewModel vm)
            vm.OpenSelectedCommand.Execute(null);
    }

    private void OnChatKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not ChatsViewModel vm)
            return;
        vm.OpenSelectedCommand.Execute(null);
        e.Handled = true;
    }
}
