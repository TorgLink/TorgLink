using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using TorgLink.Localization;
using TorgLink.Maui.Services;
using TorgLink.Maui.Voice;
using ShortP2P.MessengerServer.Contracts.Dtos.Calls;

namespace TorgLink.Maui;

/// <summary>
///     Experimental server-relay call screen. The app-level inbox watcher can open it with an incoming
///     invite already selected; P2P direct media is the next slice.
/// </summary>
public sealed class CallPage : ContentPage
{
    private static readonly VoiceNoiseSuppressionLevel[] SelectableNoiseSuppressionLevels =
    [
        VoiceNoiseSuppressionLevel.Low,
        VoiceNoiseSuppressionLevel.Moderate,
        VoiceNoiseSuppressionLevel.High,
        VoiceNoiseSuppressionLevel.VeryHigh
    ];

    private readonly ChatRepository _repo;
    private readonly UserP2pRuntime _runtime;
    private readonly VoiceCallCoordinator _calls;
    private readonly ILogger<CallPage> _logger;
    private readonly CallRingtonePlayer _ringtone;

    private readonly Label _peerLabel = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
    private readonly Label _statusLabel = new() { FontSize = 16, LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _detailLabel = new() { FontSize = 12, TextColor = Colors.Gray, LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _audioLabel = new() { FontSize = 12, TextColor = Colors.Gray, LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _audioProcessingLabel = new() { Text = "Audio processing", FontSize = 13, FontAttributes = FontAttributes.Bold };
    private readonly Label _echoCancellationLabel = new() { Text = "Echo cancellation (AEC)", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Label _noiseSuppressionLabel = new() { Text = "Noise suppression (NS)", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Label _audioHintLabel = new()
    {
        FontSize = 11,
        TextColor = Colors.Gray,
        LineBreakMode = LineBreakMode.WordWrap,
        Text = "Changes apply immediately during a call. AEC reduces echo from this device's speaker; with two devices close together, keep the volume moderate — echo can be reduced but not eliminated completely."
    };
    private readonly Label _recordingControlLabel = new() { FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Label _recordingNoticeLabel = new()
    {
        FontSize = 12,
        TextColor = Colors.OrangeRed,
        IsVisible = false,
        LineBreakMode = LineBreakMode.WordWrap
    };
    private readonly Label _recordingStatusLabel = new()
    {
        FontSize = 12,
        TextColor = Colors.Gray,
        LineBreakMode = LineBreakMode.WordWrap
    };
    private readonly Picker _policyPicker = new() { Title = "Voice bitrate policy" };
    private readonly Picker _noiseSuppressionPicker = new() { Title = "Noise suppression level" };
    private readonly Switch _echoCancellationSwitch = new() { IsToggled = true };
    private readonly Switch _noiseSuppressionSwitch = new() { IsToggled = true };
    private readonly Switch _recordCallSwitch = new() { IsToggled = false };
    private readonly Button _callButton = new() { Text = "Call" };
    private readonly Button _acceptButton = new() { Text = "Accept", IsVisible = false };
    private readonly Button _rejectButton = new() { Text = "Reject", IsVisible = false };
    private readonly Button _hangUpButton = new() { Text = "Hang up", IsVisible = false };
    private readonly Button _lowerButton = new() { Text = "Lower 2 kbit/s", IsVisible = false };
    private readonly Button _raiseButton = new() { Text = "Raise 2 kbit/s", IsVisible = false };

    private ChatEntity? _chat;
    private string _peerNetworkId = "";
    private CancellationTokenSource? _lifetime;
    private Task? _pollTask;
    private VoiceCallServerCandidate? _candidate;
    private MessengerServerConnection? _connection;
    private string? _callId;
    private CallStateResponse? _lastState;
    private IncomingVoiceCall? _incoming;
    private VoiceCallMediaTransport? _transport;
    private IVoiceCallAudioEngine? _audio;
    private bool _mediaStarted;
    private bool _mediaStarting;
    private bool _mediaStartFailed;
    private CallState? _lastLoggedState;
    private bool _busy;
    private int _appliedBitrate;
    private CallRatePolicy _policy = CallRatePolicy.Dynamic;
    private int _initialBitrate = 8;
    private bool _echoCancellationEnabled = true;
    private bool _noiseSuppressionEnabled = true;
    private bool _echoCancellationSupported = true;
    private bool _noiseSuppressionSupported = true;
    private VoiceNoiseSuppressionLevel _noiseSuppressionLevel = VoiceNoiseSuppressionLevel.High;
    private bool _suppressAudioControlEvents;
    private CallRecordingSession? _recording;
    private bool _suppressRecordSwitchEvents;
    private bool _peerRecordingWasActive;
    private bool _bitrateTracking;
    private long _bitrateWeightedMs;
    private long _bitrateTotalMs;
    private long _bitrateSegmentStartedMs;
    private int _trackedBitrateKbps;

    public CallPage(
        ChatRepository repo,
        UserP2pRuntime runtime,
        VoiceCallCoordinator calls,
        ILogger<CallPage> logger)
    {
        _repo = repo;
        _runtime = runtime;
        _calls = calls;
        _logger = logger;
        _ringtone = new CallRingtonePlayer(logger);
        Title = "Voice call (experimental)";
        _policyPicker.Items.Add("Dynamic (6–12 kbit/s)");
        _policyPicker.Items.Add("Ultra economy (fixed 6 kbit/s)");
        _policyPicker.SelectedIndex = 0;
        _policyPicker.SelectedIndexChanged += OnPolicyChanged;
        foreach (var level in SelectableNoiseSuppressionLevels)
            _noiseSuppressionPicker.Items.Add(level.ToString());
        _noiseSuppressionPicker.SelectedIndex = 2;
        _echoCancellationSwitch.Toggled += OnEchoCancellationToggled;
        _noiseSuppressionSwitch.Toggled += OnNoiseSuppressionToggled;
        _noiseSuppressionPicker.SelectedIndexChanged += OnNoiseSuppressionLevelChanged;
        _recordCallSwitch.Toggled += OnRecordCallToggled;
        _callButton.Clicked += OnCallClicked;
        _acceptButton.Clicked += OnAcceptClicked;
        _rejectButton.Clicked += OnRejectClicked;
        _hangUpButton.Clicked += OnHangUpClicked;
        _lowerButton.Clicked += OnLowerClicked;
        _raiseButton.Clicked += OnRaiseClicked;

        var echoRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        echoRow.Add(_echoCancellationLabel, 0, 0);
        echoRow.Add(_echoCancellationSwitch, 1, 0);
        var noiseRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        noiseRow.Add(_noiseSuppressionLabel, 0, 0);
        noiseRow.Add(_noiseSuppressionSwitch, 1, 0);
        var recordingRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        recordingRow.Add(_recordingControlLabel, 0, 0);
        recordingRow.Add(_recordCallSwitch, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 12,
                Children =
                {
                    _peerLabel,
                    new Label
                    {
                        Text = "Server-relay prototype. Open this screen on both devices. P2P direct mode is the next slice.",
                        FontSize = 12,
                        TextColor = Colors.Gray
                    },
                    _statusLabel,
                    _detailLabel,
                    new Label { Text = "Bitrate policy", FontSize = 12 },
                    _policyPicker,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _callButton, _acceptButton, _rejectButton, _hangUpButton }
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _lowerButton, _raiseButton }
                    },
                    _audioProcessingLabel,
                    echoRow,
                    noiseRow,
                    _noiseSuppressionPicker,
                    _audioHintLabel,
                    _audioLabel,
                    recordingRow,
                    _recordingNoticeLabel,
                    _recordingStatusLabel
                }
            }
        };
    }

    public int ChatId { get; set; }

    /// <summary>Set by the app-level incoming-call watcher so the screen opens with Accept/Reject.</summary>
    public IncomingVoiceCall? InitialIncoming { get; set; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _logger.LogInformation(
            "Call page opening: chat={ChatId} incoming={HasIncoming}",
            ChatId,
            InitialIncoming is not null);
        try
        {
            var chat = await _repo.GetChatAsync(ChatId).ConfigureAwait(true);
            if (chat is null)
            {
                await DisplayAlert("Call", "Chat not found.", "OK").ConfigureAwait(true);
                await Navigation.PopAsync().ConfigureAwait(true);
                return;
            }

            _chat = chat;
            _peerNetworkId = chat.PeerNetworkIdShort;
            _peerLabel.Text = chat.PeerNickname;
            _statusLabel.Text = "Idle. Press Call or wait for an invite.";
            _detailLabel.Text = "Voice: Opus 6–12 kbit/s per direction; server relay uses 60 ms frames.";
            _audioLabel.Text = "Audio: on-device capture/playback. AEC and noise suppression can be changed below, including during a call.";
            InitializeAudioProcessingControls();
            _recordingControlLabel.Text = LocalizationUtils.GetStringByKey("call.record");
            _recordingNoticeLabel.IsVisible = false;
            _recordingStatusLabel.Text = "";
            _peerRecordingWasActive = false;
            _suppressRecordSwitchEvents = true;
            _recordCallSwitch.IsToggled = false;
            _recordCallSwitch.IsEnabled = true;
            _suppressRecordSwitchEvents = false;
            if (InitialIncoming is not null)
            {
                _incoming = InitialIncoming;
                ApplyIncomingUi(InitialIncoming);
            }
            _lifetime = new CancellationTokenSource();
            _pollTask = Task.Run(() => PollLoopAsync(_lifetime.Token));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call page appear failed");
            _statusLabel.Text = ex.Message;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _logger.LogInformation("Call page closing: chat={ChatId} call={CallId}", ChatId, _callId);
        _lifetime?.Cancel();
        _ = CleanupAsync();
    }

    private void OnPolicyChanged(object? sender, EventArgs e)
    {
        if (_callId is not null)
            return;
        _policy = _policyPicker.SelectedIndex == 1 ? CallRatePolicy.UltraEconomy : CallRatePolicy.Dynamic;
        _initialBitrate = _policy == CallRatePolicy.UltraEconomy ? 6 : 8;
    }

    private void InitializeAudioProcessingControls()
    {
        _suppressAudioControlEvents = true;
        _echoCancellationSupported = true;
        _noiseSuppressionSupported = true;
        _echoCancellationEnabled = true;
        _echoCancellationSwitch.IsToggled = true;
        _echoCancellationSwitch.IsEnabled = true;

        var configured = _runtime.Settings.VoiceNoiseSuppressionLevel.ToAudioEngineLevel();
        if (configured == VoiceNoiseSuppressionLevel.Off)
        {
            _noiseSuppressionEnabled = false;
            _noiseSuppressionLevel = VoiceNoiseSuppressionLevel.High;
        }
        else
        {
            _noiseSuppressionEnabled = true;
            _noiseSuppressionLevel = configured;
        }

        _noiseSuppressionSwitch.IsToggled = _noiseSuppressionEnabled;
        _noiseSuppressionSwitch.IsEnabled = true;
        var index = Array.IndexOf(SelectableNoiseSuppressionLevels, _noiseSuppressionLevel);
        _noiseSuppressionPicker.SelectedIndex = index >= 0 ? index : 2;
        _noiseSuppressionPicker.IsEnabled = _noiseSuppressionEnabled;
        _suppressAudioControlEvents = false;
    }

    private void OnEchoCancellationToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressAudioControlEvents)
            return;
        _echoCancellationEnabled = e.Value;
        _audio?.SetEchoCancellation(_echoCancellationEnabled);
        LogAudioProcessingChanged();
        UpdateAudioProcessingLabel();
    }

    private void OnNoiseSuppressionToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressAudioControlEvents)
            return;
        _noiseSuppressionEnabled = e.Value;
        _noiseSuppressionPicker.IsEnabled = e.Value;
        ApplyNoiseSuppression();
    }

    private void OnNoiseSuppressionLevelChanged(object? sender, EventArgs e)
    {
        if (_suppressAudioControlEvents)
            return;
        var index = _noiseSuppressionPicker.SelectedIndex;
        if (index < 0 || index >= SelectableNoiseSuppressionLevels.Length)
            return;
        _noiseSuppressionLevel = SelectableNoiseSuppressionLevels[index];
        if (_noiseSuppressionEnabled)
            ApplyNoiseSuppression();
        else
            UpdateAudioProcessingLabel();
    }

    private void ApplyNoiseSuppression()
    {
        _audio?.SetNoiseSuppression(_noiseSuppressionEnabled
            ? _noiseSuppressionLevel
            : VoiceNoiseSuppressionLevel.Off);
        LogAudioProcessingChanged();
        UpdateAudioProcessingLabel();
    }

    private void LogAudioProcessingChanged()
    {
        _logger.LogInformation(
            "Call audio processing changed: aec={AecEnabled} nsEnabled={NsEnabled} nsLevel={NsLevel}",
            _echoCancellationEnabled,
            _noiseSuppressionEnabled,
            _noiseSuppressionEnabled ? _noiseSuppressionLevel : VoiceNoiseSuppressionLevel.Off);
    }

    private void UpdateAudioProcessingLabel()
    {
        if (_audio is null)
            return;
        var frameMs = _lastState?.FrameMs > 0 ? _lastState.FrameMs : 60;
        var ns = _noiseSuppressionEnabled ? _noiseSuppressionLevel.ToString() : "Off";
        _audioLabel.Text =
            $"On-device audio · Opus {_appliedBitrate} kbit/s · {frameMs} ms · AEC {(_echoCancellationEnabled ? "on" : "off")} · NS {ns}";
    }

    private async void OnRecordCallToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressRecordSwitchEvents)
            return;

        var enabled = e.Value;
        _recordingStatusLabel.Text = enabled
            ? LocalizationUtils.GetStringByKey(_mediaStarted ? "call.recording_active" : "call.recording_armed")
            : "";

        if (_connection is null || _callId is null)
            return;

        try
        {
            var state = await _calls.SetRecordingAsync(_connection, _callId, enabled).ConfigureAwait(true);
            _lastState = state;
            await UpdatePeerRecordingNoticeAsync(state.RecordingByPeer).ConfigureAwait(true);
            if (_mediaStarted)
            {
                if (enabled)
                {
                    await EnsureRecordingStartedAsync(state).ConfigureAwait(true);
                }
                else
                {
                    if (_recording is null)
                        _recordingStatusLabel.Text = "";
                    await StopRecordingSessionAsync().ConfigureAwait(true);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call recording change failed");
            _recordingStatusLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("call.recording_change_failed", ex.Message);
            _suppressRecordSwitchEvents = true;
            _recordCallSwitch.IsToggled = !enabled;
            _suppressRecordSwitchEvents = false;
        }
    }

    private async Task EnsureRecordingStartedAsync(CallStateResponse state)
    {
        if (_recording is not null || _audio is null || !_mediaStarted)
            return;

        if (!state.RecordingByMe && _connection is not null && _callId is not null)
        {
            state = await _calls.SetRecordingAsync(_connection, _callId, true).ConfigureAwait(true);
            _lastState = state;
            await UpdatePeerRecordingNoticeAsync(state.RecordingByPeer).ConfigureAwait(true);
        }

        var session = new CallRecordingSession(_audio, _logger);
        session.Start();
        _recording = session;
        _recordingStatusLabel.Text = LocalizationUtils.GetStringByKey("call.recording_active");
    }

    private async Task StopRecordingSessionAsync()
    {
        var session = _recording;
        if (session is null)
            return;
        _recording = null;

        var averageKbps = GetCurrentAverageBitrateKbps();
        var directory = RecordingStorage.ResolveDirectory();
        var peerNickname = _chat?.PeerNickname ?? "peer";
        await MainThread.InvokeOnMainThreadAsync(() =>
            _recordingStatusLabel.Text = LocalizationUtils.GetStringByKey("call.recording_saving")).ConfigureAwait(false);

        var result = await session.StopAsync(averageKbps, peerNickname, directory).ConfigureAwait(false);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            _recordingStatusLabel.Text = result.Ok
                ? LocalizationUtils.GetStringByKeyWithFormat("call.recording_saved", result.FilePath ?? "")
                : LocalizationUtils.GetStringByKeyWithFormat("call.recording_failed", result.Error ?? "unknown");
        }).ConfigureAwait(false);
    }

    private async Task UpdatePeerRecordingNoticeAsync(bool peerRecording)
    {
        var playStarted = false;
        var playStopped = false;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (peerRecording)
            {
                _recordingNoticeLabel.Text = LocalizationUtils.GetStringByKey("call.recording_notice");
                _recordingNoticeLabel.IsVisible = true;
                if (!_peerRecordingWasActive)
                {
                    _peerRecordingWasActive = true;
                    playStarted = true;
                }
            }
            else
            {
                _recordingNoticeLabel.IsVisible = false;
                if (_peerRecordingWasActive)
                {
                    _peerRecordingWasActive = false;
                    playStopped = true;
                }
            }
        }).ConfigureAwait(false);

        if (playStarted)
            _ = RecordingNoticePlayer.PlayAsync(true, _logger);
        else if (playStopped)
            _ = RecordingNoticePlayer.PlayAsync(false, _logger);
    }

    private void BeginBitrateTracking(int bitrateKbps)
    {
        _bitrateTracking = true;
        _trackedBitrateKbps = Math.Clamp(bitrateKbps, 6, 12);
        _bitrateWeightedMs = 0;
        _bitrateTotalMs = 0;
        _bitrateSegmentStartedMs = Environment.TickCount64;
    }

    private void TrackBitrateChange(int bitrateKbps)
    {
        if (!_bitrateTracking)
            return;
        var now = Environment.TickCount64;
        var elapsed = Math.Max(0, now - _bitrateSegmentStartedMs);
        _bitrateWeightedMs += elapsed * _trackedBitrateKbps;
        _bitrateTotalMs += elapsed;
        _bitrateSegmentStartedMs = now;
        _trackedBitrateKbps = Math.Clamp(bitrateKbps, 6, 12);
    }

    private int GetCurrentAverageBitrateKbps()
    {
        if (!_bitrateTracking)
            return Math.Clamp(_appliedBitrate > 0 ? _appliedBitrate : 8, 6, 12);
        var now = Environment.TickCount64;
        var elapsed = Math.Max(0, now - _bitrateSegmentStartedMs);
        var weighted = _bitrateWeightedMs + elapsed * _trackedBitrateKbps;
        var total = _bitrateTotalMs + elapsed;
        if (total <= 0)
            return _trackedBitrateKbps;
        return Math.Clamp(
            (int)Math.Round(weighted / (double)total, MidpointRounding.AwayFromZero),
            6,
            12);
    }

    private void ResetRecordSwitch()
    {
        _suppressRecordSwitchEvents = true;
        _recordCallSwitch.IsToggled = false;
        _suppressRecordSwitchEvents = false;
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_incoming is null && _connection is null && _callId is null)
                {
                    var incoming = await _calls.PollIncomingAsync(_peerNetworkId, cancellationToken).ConfigureAwait(false);
                    if (incoming is not null)
                    {
                        _incoming = incoming;
                        await MainThread.InvokeOnMainThreadAsync(() => ApplyIncomingUi(incoming)).ConfigureAwait(false);
                    }
                }
                else if (_connection is not null && _callId is not null)
                {
                    var state = await _calls.GetStateAsync(_connection, _callId, cancellationToken).ConfigureAwait(false);
                    await MainThread.InvokeOnMainThreadAsync(() => ApplyStateAsync(state)).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Call polling failed");
                await _ringtone.StopAsync().ConfigureAwait(false);
                if (_connection is not null && _callId is not null)
                    await MainThread.InvokeOnMainThreadAsync(() => _statusLabel.Text = $"Call state error: {ex.Message}").ConfigureAwait(false);
            }

            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(600), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void ApplyIncomingUi(IncomingVoiceCall incoming)
    {
        _logger.LogInformation(
            "Incoming call shown: call={CallId} chat={ChatId} server={Server} bitrate={BitrateKbps}",
            incoming.Invite.CallId,
            ChatId,
            incoming.Connection.Entity.BaseUrl,
            incoming.Invite.BitrateKbps);
        _statusLabel.Text = $"Incoming call from {_peerNetworkId}";
        _detailLabel.Text = $"Server: {incoming.Connection.Entity.BaseUrl} · policy {incoming.Invite.RatePolicy} · {incoming.Invite.BitrateKbps} kbit/s";
        _acceptButton.IsVisible = true;
        _rejectButton.IsVisible = true;
        _callButton.IsEnabled = false;
        _policyPicker.IsEnabled = false;
    }

    private async Task ApplyStateAsync(CallStateResponse state)
    {
        _lastState = state;
        if (_lastLoggedState != state.State)
        {
            _lastLoggedState = state.State;
            _logger.LogInformation(
                "Call state changed: call={CallId} state={State} generation={Generation} reason={Reason}",
                state.CallId,
                state.State,
                state.Generation,
                state.Reason ?? "-");
        }

        if (state.State == CallState.Invited)
            _ringtone.Start();

        if (state.State == CallState.Accepted && !_mediaStarted && !_mediaStarting && !_mediaStartFailed)
        {
            await _ringtone.StopAsync().ConfigureAwait(true);
            await UpdatePeerRecordingNoticeAsync(state.RecordingByPeer).ConfigureAwait(true);
            _statusLabel.Text = "Accepted. Starting audio…";
            await StartMediaAsync(state).ConfigureAwait(true);
            return;
        }

        if (state.State is CallState.Rejected or CallState.Failed or CallState.Ended)
        {
            await _ringtone.StopAsync().ConfigureAwait(true);
            await StopMediaAsync().ConfigureAwait(true);
            _statusLabel.Text = state.State switch
            {
                CallState.Rejected => "Call rejected." + (state.Reason is null ? "" : $" {state.Reason}"),
                CallState.Failed => "Call failed." + (state.Reason is null ? "" : $" {state.Reason}"),
                _ => "Call ended." + (state.Reason is null ? "" : $" {state.Reason}")
            };
            _detailLabel.Text = $"Server: {_connection?.Entity.BaseUrl ?? "—"} · call {state.CallId}";
            ResetButtons();
            _connection = null;
            _callId = null;
            _candidate = null;
            _lastState = null;
            _incoming = null;
            return;
        }

        if (state.State == CallState.Accepted && _mediaStarted)
        {
            await _ringtone.StopAsync().ConfigureAwait(true);
            await UpdatePeerRecordingNoticeAsync(state.RecordingByPeer).ConfigureAwait(true);
            if (state.BitrateKbps != _appliedBitrate)
            {
                TrackBitrateChange(state.BitrateKbps);
                _appliedBitrate = state.BitrateKbps;
                _audio?.SetBitrateKbps(state.BitrateKbps);
            }

            _statusLabel.Text = "In call";
            _detailLabel.Text = $"Server: {_connection?.Entity.BaseUrl} · {state.BitrateKbps} kbit/s per direction · gen {state.Generation}";
            _hangUpButton.IsVisible = true;
            _lowerButton.IsVisible = state.RatePolicy == CallRatePolicy.Dynamic && state.BitrateKbps > 6;
            _raiseButton.IsVisible = state.RatePolicy == CallRatePolicy.Dynamic && state.BitrateKbps < 12;
            _callButton.IsEnabled = false;
            _acceptButton.IsVisible = false;
            _rejectButton.IsVisible = false;
            _policyPicker.IsEnabled = false;
        }
    }

    private async Task StartMediaAsync(CallStateResponse state)
    {
        if (_mediaStarted || _mediaStarting || _mediaStartFailed)
            return;
        if (state.Relay is null)
        {
            _logger.LogWarning(
                "Call accepted without relay info: call={CallId} chat={ChatId}",
                state.CallId,
                ChatId);
            _statusLabel.Text = "Accepted, but the server returned no relay address.";
            _mediaStartFailed = true;
            return;
        }

        _mediaStarting = true;
        try
        {
            _logger.LogInformation(
                "Call media starting: call={CallId} relay={RelayHost}:{RelayPort} slot={Slot} frameMs={FrameMs} bitrate={BitrateKbps} aec={AecEnabled} nsEnabled={NsEnabled} nsLevel={NsLevel}",
                state.CallId,
                state.Relay.Host,
                state.Relay.Port,
                state.Relay.Slot,
                state.FrameMs,
                state.BitrateKbps,
                _echoCancellationEnabled,
                _noiseSuppressionEnabled,
                _noiseSuppressionLevel);
            _audio = VoiceCallAudioEngineFactory.Create(_logger);
            if (!_audio.IsSupported)
            {
                _statusLabel.Text = "Audio path is not implemented on this platform in the prototype.";
                _mediaStartFailed = true;
                return;
            }

            var aecSupported = _audio.SupportsEchoCancellation;
            var nsSupported = _audio.SupportsNoiseSuppression;
            _echoCancellationSupported = aecSupported;
            _noiseSuppressionSupported = nsSupported;
            if (!aecSupported)
            {
                _logger.LogWarning("Call audio: AEC is not available on this device; disabling the AEC switch");
                _echoCancellationEnabled = false;
            }
            if (!nsSupported)
            {
                _logger.LogWarning("Call audio: NS is not available on this device; disabling the NS switch");
                _noiseSuppressionEnabled = false;
            }
            _suppressAudioControlEvents = true;
            _echoCancellationSwitch.IsToggled = _echoCancellationEnabled;
            _noiseSuppressionSwitch.IsToggled = _noiseSuppressionEnabled;
            _suppressAudioControlEvents = false;
            _echoCancellationSwitch.IsEnabled = aecSupported;
            _noiseSuppressionSwitch.IsEnabled = nsSupported;
            _noiseSuppressionPicker.IsEnabled = nsSupported && _noiseSuppressionEnabled;

            _audio.EncodedFrameReady += OnEncodedFrameReady;
            _audio.AudioError += OnAudioError;
            _transport = new VoiceCallMediaTransport(_logger);
            _transport.Start(state.Relay, frame => _audio?.EnqueueEncodedFrame(frame));
            await _audio.StartAsync(new VoiceCallAudioOptions
            {
                BitrateKbps = state.BitrateKbps,
                FrameMs = state.FrameMs,
                NoiseSuppressionLevel = _noiseSuppressionEnabled
                    ? _noiseSuppressionLevel
                    : VoiceNoiseSuppressionLevel.Off,
                EchoCancellationEnabled = _echoCancellationEnabled
            }).ConfigureAwait(true);
            _mediaStarted = true;
            _appliedBitrate = state.BitrateKbps;
            BeginBitrateTracking(state.BitrateKbps);
            _statusLabel.Text = "In call";
            UpdateAudioProcessingLabel();
            await UpdatePeerRecordingNoticeAsync(state.RecordingByPeer).ConfigureAwait(true);
            _logger.LogInformation(
                "Call audio started: call={CallId} relay={RelayHost}:{RelayPort} slot={Slot} bitrate={BitrateKbps} frameMs={FrameMs} aec={AecEnabled} nsEnabled={NsEnabled} nsLevel={NsLevel}",
                state.CallId,
                state.Relay.Host,
                state.Relay.Port,
                state.Relay.Slot,
                state.BitrateKbps,
                state.FrameMs,
                _echoCancellationEnabled,
                _noiseSuppressionEnabled,
                _noiseSuppressionLevel);

            try
            {
                if (_recordCallSwitch.IsToggled)
                {
                    await EnsureRecordingStartedAsync(state).ConfigureAwait(true);
                }
                else if (state.RecordingByMe && _connection is not null && _callId is not null)
                {
                    var cleared = await _calls.SetRecordingAsync(_connection, _callId, false).ConfigureAwait(true);
                    _lastState = cleared;
                    await UpdatePeerRecordingNoticeAsync(cleared.RecordingByPeer).ConfigureAwait(true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Call recording start failed");
                _recordingStatusLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("call.recording_failed", ex.Message);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call media start failed");
            _statusLabel.Text = $"Audio start failed: {ex.Message}";
            await StopMediaAsync().ConfigureAwait(true);
            _mediaStartFailed = true;
        }
        finally
        {
            _mediaStarting = false;
        }
    }

    private void OnEncodedFrameReady(byte[] frame)
    {
        var transport = _transport;
        if (transport is null)
            return;
        _ = SendFrameAsync(transport, frame);
    }

    private async Task SendFrameAsync(VoiceCallMediaTransport transport, byte[] frame)
    {
        try
        {
            await transport.SendFrameAsync(frame).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Call audio send failed");
        }
    }

    private void OnAudioError(string message)
    {
        _logger.LogWarning("Call audio error: {Message}", message);
        _ = MainThread.InvokeOnMainThreadAsync(() =>
        {
            _statusLabel.Text = $"Audio error: {message}";
            _audioLabel.Text = $"Audio error: {message}";
        });
    }

    private async Task StopMediaAsync()
    {
        await _ringtone.StopAsync().ConfigureAwait(true);
        if (_audio is not null)
        {
            _audio.EncodedFrameReady -= OnEncodedFrameReady;
            _audio.AudioError -= OnAudioError;
            try
            {
                await _audio.StopAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Call audio stop failed");
            }

            await _audio.DisposeAsync().ConfigureAwait(true);
            _audio = null;
        }

        if (_transport is not null)
        {
            await _transport.DisposeAsync().ConfigureAwait(true);
            _transport = null;
        }

        await UpdatePeerRecordingNoticeAsync(false).ConfigureAwait(true);
        await StopRecordingSessionAsync().ConfigureAwait(true);
        _bitrateTracking = false;
        _bitrateWeightedMs = 0;
        _bitrateTotalMs = 0;
        _bitrateSegmentStartedMs = 0;
        _trackedBitrateKbps = 0;
        ResetRecordSwitch();

        _mediaStarted = false;
        _mediaStartFailed = false;
        _lastLoggedState = null;
        _appliedBitrate = 0;
        _echoCancellationSwitch.IsEnabled = _echoCancellationSupported;
        _noiseSuppressionSwitch.IsEnabled = _noiseSuppressionSupported;
        _noiseSuppressionPicker.IsEnabled = _noiseSuppressionSupported && _noiseSuppressionEnabled;
    }

    private async void OnCallClicked(object? sender, EventArgs e)
    {
        if (_busy || _callId is not null || _incoming is not null)
            return;
        _busy = true;
        try
        {
            _recordingStatusLabel.Text = "";
            _statusLabel.Text = "Looking for a common server with a free relay…";
            var candidates = await _calls.GetServerCandidatesAsync(_peerNetworkId).ConfigureAwait(true);
            if (candidates.Count == 0)
            {
                await _ringtone.StopAsync().ConfigureAwait(true);
                _statusLabel.Text = "No common server with free relay capacity, or peer is offline.";
                return;
            }

            _candidate = candidates[0];
            var candidate = _candidate;
            _statusLabel.Text = $"Calling via {candidate.Connection.Entity.BaseUrl} (free relays: {candidate.Capacity.FreeRelays})…";
            var callId = Guid.NewGuid().ToString("N");
            var state = await _calls.InviteAsync(candidate, new CallInviteRequest
            {
                CallId = callId,
                TargetNetworkId = _peerNetworkId,
                Mode = CallMode.Server,
                RatePolicy = _policy,
                BitrateKbps = _initialBitrate,
                FrameMs = 60,
                Recording = _recordCallSwitch.IsToggled
            }).ConfigureAwait(true);
            _callId = callId;
            _connection = candidate.Connection;
            _lastState = state;
            _logger.LogInformation(
                "Call invite sent: call={CallId} chat={ChatId} server={Server} bitrate={BitrateKbps} frameMs={FrameMs}",
                callId,
                ChatId,
                candidate.Connection.Entity.BaseUrl,
                _initialBitrate,
                60);
            _statusLabel.Text = "Ringing…";
            _detailLabel.Text = $"Server: {candidate.Connection.Entity.BaseUrl} · free relays before call: {candidate.Capacity.FreeRelays}";
            _hangUpButton.IsVisible = true;
            _callButton.IsEnabled = false;
            _policyPicker.IsEnabled = false;
            _ringtone.Start();
            if (_recordCallSwitch.IsToggled)
                _recordingStatusLabel.Text = LocalizationUtils.GetStringByKey("call.recording_armed");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call invite failed");
            await _ringtone.StopAsync().ConfigureAwait(true);
            _statusLabel.Text = $"Could not invite: {ex.Message}";
            _callId = null;
            _connection = null;
            _candidate = null;
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnAcceptClicked(object? sender, EventArgs e)
    {
        if (_busy || _incoming is null)
            return;
        _busy = true;
        try
        {
            var incoming = _incoming;
            _connection = incoming.Connection;
            _callId = incoming.Invite.CallId;
            _logger.LogInformation(
                "Call accept clicked: call={CallId} chat={ChatId} server={Server}",
                _callId,
                ChatId,
                incoming.Connection.Entity.BaseUrl);
            _statusLabel.Text = "Accepting…";
            var state = await _calls.AcceptAsync(incoming).ConfigureAwait(true);
            _lastState = state;
            _incoming = null;
            _acceptButton.IsVisible = false;
            _rejectButton.IsVisible = false;
            _detailLabel.Text = $"Server: {_connection.Entity.BaseUrl} · {state.BitrateKbps} kbit/s";
            _logger.LogInformation(
                "Call accept result: call={CallId} state={State} relay={RelayHost}:{RelayPort} slot={Slot} reason={Reason}",
                state.CallId,
                state.State,
                state.Relay?.Host ?? "-",
                state.Relay?.Port ?? 0,
                state.Relay?.Slot ?? -1,
                state.Reason ?? "-");
            if (state.State == CallState.Accepted)
                await StartMediaAsync(state).ConfigureAwait(true);
            else
                _statusLabel.Text = state.State == CallState.Failed ? $"Call failed: {state.Reason}" : "Call not accepted.";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call accept failed");
            _statusLabel.Text = $"Could not accept: {ex.Message}";
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnRejectClicked(object? sender, EventArgs e)
    {
        if (_busy || _incoming is null)
            return;
        _busy = true;
        try
        {
            await _calls.RejectAsync(_incoming, "Declined").ConfigureAwait(true);
            _incoming = null;
            _statusLabel.Text = "Call declined.";
            ResetButtons();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Could not reject: {ex.Message}";
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnHangUpClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;
        _busy = true;
        try
        {
            await EndCurrentCallAsync().ConfigureAwait(true);
            _statusLabel.Text = "Call ended.";
            ResetButtons();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Call end request failed");
            await StopMediaAsync().ConfigureAwait(true);
            _statusLabel.Text = "Call ended locally.";
            ResetButtons();
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnLowerClicked(object? sender, EventArgs e) => await ChangeRateAsync(-2).ConfigureAwait(true);

    private async void OnRaiseClicked(object? sender, EventArgs e) => await ChangeRateAsync(+2).ConfigureAwait(true);

    private async Task ChangeRateAsync(int delta)
    {
        if (_busy || _lastState is null || _connection is null || _callId is null ||
            _lastState.State != CallState.Accepted || _lastState.RatePolicy != CallRatePolicy.Dynamic)
            return;
        var next = Math.Clamp(_lastState.BitrateKbps + delta, 6, 12);
        if (next == _lastState.BitrateKbps)
            return;
        _busy = true;
        try
        {
            var state = await _calls.ChangeRateAsync(_connection, _callId, _lastState.Generation, next).ConfigureAwait(true);
            _lastState = state;
            TrackBitrateChange(state.BitrateKbps);
            _appliedBitrate = state.BitrateKbps;
            _audio?.SetBitrateKbps(state.BitrateKbps);
            _detailLabel.Text = $"Server: {_connection.Entity.BaseUrl} · {state.BitrateKbps} kbit/s per direction · gen {state.Generation}";
            _lowerButton.IsVisible = state.BitrateKbps > 6;
            _raiseButton.IsVisible = state.BitrateKbps < 12;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Rate change failed: {ex.Message}";
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task EndCurrentCallAsync()
    {
        await _ringtone.StopAsync().ConfigureAwait(true);
        if (_connection is not null && _callId is not null)
        {
            try
            {
                await _calls.EndAsync(_connection, _callId).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "End call failed");
            }
        }

        await StopMediaAsync().ConfigureAwait(true);
        _connection = null;
        _callId = null;
        _candidate = null;
        _lastState = null;
        _incoming = null;
    }

    private void ResetButtons()
    {
        _callButton.IsEnabled = true;
        _callButton.IsVisible = true;
        _acceptButton.IsVisible = false;
        _rejectButton.IsVisible = false;
        _hangUpButton.IsVisible = false;
        _lowerButton.IsVisible = false;
        _raiseButton.IsVisible = false;
        _policyPicker.IsEnabled = true;
        _mediaStartFailed = false;
        _mediaStarting = false;
    }

    private async Task CleanupAsync()
    {
        try
        {
            await EndCurrentCallAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Call cleanup failed");
        }
        finally
        {
            await _ringtone.DisposeAsync().ConfigureAwait(false);
        }
    }
}
