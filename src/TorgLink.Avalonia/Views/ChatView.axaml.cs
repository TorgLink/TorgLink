using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia.Views;

public partial class ChatView : UserControl
{
    private ChatViewModel? _bound;

    public ChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => DetachVm();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        DetachVm();
        if (DataContext is ChatViewModel vm)
        {
            _bound = vm;
            vm.MessagesReloaded += OnMessagesReloaded;
            ScrollToEnd();
        }
    }

    private void DetachVm()
    {
        if (_bound != null)
            _bound.MessagesReloaded -= OnMessagesReloaded;
        _bound = null;
    }

    private void OnMessagesReloaded(object? sender, EventArgs e) => ScrollToEnd();

    private void ScrollToEnd()
    {
        Dispatcher.UIThread.Post(() =>
        {
            MessagesScroll.ScrollToEnd();
        }, DispatcherPriority.Background);
    }

    private void OnDraftKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            return;
        if (DataContext is not ChatViewModel vm)
            return;
        e.Handled = true;
        if (vm.SendCommand.CanExecute(null))
            vm.SendCommand.Execute(null);
    }
}
