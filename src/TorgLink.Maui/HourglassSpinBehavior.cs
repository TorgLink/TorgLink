namespace TorgLink.Maui;

/// <summary>
/// Flips hourglass glyphs while the bound <see cref="MessageRowVm.ShowBusyHourglass"/> is true.
/// Survives CollectionView recycling via BindingContext / IsVisible changes.
/// </summary>
public sealed class HourglassSpinBehavior : Behavior<Label>
{
    private static readonly string[] Frames = ["\u231b", "\u23f3"];

    private Label? _label;
    private CancellationTokenSource? _cts;
    private int _frame;
    private bool _ownsText;

    protected override void OnAttachedTo(Label bindable)
    {
        base.OnAttachedTo(bindable);
        _label = bindable;
        bindable.BindingContextChanged += OnBindingContextChanged;
        bindable.PropertyChanged += OnLabelPropertyChanged;
        SyncAnimation();
    }

    protected override void OnDetachingFrom(Label bindable)
    {
        StopAnimation();
        RestoreBoundText(bindable);
        bindable.BindingContextChanged -= OnBindingContextChanged;
        bindable.PropertyChanged -= OnLabelPropertyChanged;
        _label = null;
        base.OnDetachingFrom(bindable);
    }

    private void OnBindingContextChanged(object? sender, EventArgs e) => SyncAnimation();

    private void OnLabelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(VisualElement.IsVisible) or nameof(BindableObject.BindingContext))
            SyncAnimation();
    }

    private void SyncAnimation()
    {
        var label = _label;
        if (label == null)
            return;

        var busy = label.IsVisible &&
                   label.BindingContext is MessageRowVm { ShowBusyHourglass: true };
        if (busy)
            StartAnimation(label);
        else
        {
            StopAnimation();
            RestoreBoundText(label);
        }
    }

    private void StartAnimation(Label label)
    {
        if (_cts != null)
            return;

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _frame = 0;
        _ownsText = true;
        label.Text = Frames[0];
        _ = RunAsync(label, ct);
    }

    /// <summary>
    /// Assigning <see cref="Label.Text"/> replaces the XAML binding; put the binding back so
    /// recycled rows and delivered messages show the glyph from the view model again.
    /// </summary>
    private void RestoreBoundText(Label label)
    {
        if (!_ownsText)
            return;
        _ownsText = false;
        label.SetBinding(Label.TextProperty, nameof(MessageRowVm.DeliveryGlyph));
    }

    private void StopAnimation()
    {
        var cts = Interlocked.Exchange(ref _cts, null);
        if (cts == null)
            return;
        try
        {
            cts.Cancel();
        }
        catch
        {
            // ignore
        }

        cts.Dispose();
    }

    private async Task RunAsync(Label label, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(450, ct).ConfigureAwait(true);
                if (ct.IsCancellationRequested || !ReferenceEquals(_label, label))
                    break;
                if (!label.IsVisible || label.BindingContext is not MessageRowVm { ShowBusyHourglass: true })
                    break;

                _frame = (_frame + 1) % Frames.Length;
                label.Text = Frames[_frame];
            }
        }
        catch (OperationCanceledException)
        {
            // expected
        }
    }
}
