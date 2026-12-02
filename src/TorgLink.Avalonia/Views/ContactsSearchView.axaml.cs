using Avalonia.Controls;
using Avalonia.Input;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia.Views;

public partial class ContactsSearchView : UserControl
{
    public ContactsSearchView()
    {
        InitializeComponent();
    }

    private void OnQueryKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not ContactsSearchViewModel vm)
            return;
        e.Handled = true;
        if (vm.SearchCommand.CanExecute(null))
            vm.SearchCommand.Execute(null);
    }

    private void OnItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is ContactsSearchViewModel vm)
            vm.OpenSelectedCommand.Execute(null);
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not ContactsSearchViewModel vm)
            return;
        e.Handled = true;
        vm.OpenSelectedCommand.Execute(null);
    }
}
