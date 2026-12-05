using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using FluentAvalonia.UI.Controls;
using HaDesktop.Core.Diagnostics;
using HaDesktop.Core.Ha;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class ConnectionPage : SettingsPage
{
    public ConnectionPage()
    {
        InitializeComponent();
        UpdateConnectionUi();
        _ = RefreshUpdatesThenInstanceInfoAsync();
    }

    protected override void OnConnectionChanged() => Refresh();
    protected override void OnLanguageChanged() => Refresh();

    private void Refresh()
    {
        UpdateConnectionUi();
        _ = RefreshUpdatesThenInstanceInfoAsync();
    }

    /// <summary>
    /// Runs sequentially, not as two independent fire-and-forget calls — isolates the two so a
    /// problem in the newer instance-info fetch (system_health/info, supervisor/api) can't also
    /// take down the Updates card by sharing a hung connection.
    /// </summary>
    private async Task RefreshUpdatesThenInstanceInfoAsync()
    {
        await RefreshUpdatesAsync();
        await RefreshInstanceInfoAsync();
    }

    private int _updatesRefreshToken;

    private static readonly HashSet<string> UpdateAttributes = new() { "friendly_name", "installed_version", "latest_version", "supported_features" };
    private const long UpdateFeatureInstall = 1; // UpdateEntityFeature.INSTALL in HA core

    private async Task RefreshUpdatesAsync()
    {
        var myToken = ++_updatesRefreshToken;
        var card = UpdatesCard;

        if (HaSession.Client is not { } client)
        {
            card.IsVisible = false;
            return;
        }

        List<HaEntityState> states;
        try
        {
            states = await client.GetStatesAsync(id => id.StartsWith("update.", StringComparison.Ordinal), UpdateAttributes);
        }
        catch (Exception ex)
        {
            Log.Swallowed(ex);
            if (myToken == _updatesRefreshToken) card.IsVisible = false;
            return;
        }

        if (myToken != _updatesRefreshToken) return; // superseded by a later call while we were awaiting

        // Match HA's own Updates view: only entities with a pending update (state "on"),
        // not the full list of update.* entities (most of which are just up to date).
        var pending = states.Where(s => s.State == "on")
            .OrderBy(HaEntityDisplay.LabelFor, StringComparer.OrdinalIgnoreCase)
            .ToList();

        card.Items.Clear();
        card.IsVisible = true;

        if (pending.Count == 0)
        {
            card.Items.Add(new FASettingsExpanderItem { Content = Loc.Instance.Tr("Updates.None") });
            return;
        }

        // Grouped by install type like HA: updates it can install itself first, then the manual ones.
        var byInstallType = pending.ToLookup(CanInstall);
        var manualHeaderAdded = false;

        foreach (var update in byInstallType[true].Concat(byInstallType[false]))
        {
            var canInstall = CanInstall(update);
            if (!canInstall && !manualHeaderAdded)
            {
                card.Items.Add(new FASettingsExpanderItem
                {
                    Content = new TextBlock { Text = Loc.Instance.Tr("Updates.ManualHeader"), Classes = { "bodyStrong" } },
                });
                manualHeaderAdded = true;
            }

            var installed = update.Attributes.TryGetValue("installed_version", out var iv) ? iv?.ToString() : null;
            var latest = update.Attributes.TryGetValue("latest_version", out var lv) ? lv?.ToString() : null;
            var name = HaEntityDisplay.LabelFor(update);

            var row = new FASettingsExpanderItem
            {
                Content = new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = name, Classes = { "body" }, TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = $"{installed ?? "?"} → {latest ?? "?"}", Classes = { "caption", "caution" } },
                    },
                },
            };
            card.Items.Add(row);

            if (!canInstall) continue; // update.install would fail, so no button

            var updateButton = new Button { Content = Loc.Instance.Tr("Updates.Update") };
            AutomationProperties.SetName(updateButton, $"{Loc.Instance.Tr("Updates.Update")}: {name}");
            var entityId = update.EntityId;
            updateButton.Click += async (_, _) =>
            {
                updateButton.IsEnabled = false;
                updateButton.Content = Loc.Instance.Tr("Updates.Updating");
                try
                {
                    await HaSession.Client!.CallServiceAsync("update", "install", entityId);
                }
                catch (Exception ex)
                {
                    Log.Swallowed(ex);
                    // best effort — the list is rebuilt below regardless, so the user can retry
                }
                await RefreshUpdatesAsync();
            };
            row.Footer = updateButton;
        }
    }

    /// <summary>False for updates that have to be installed manually (some firmware, for instance).</summary>
    private static bool CanInstall(HaEntityState update) =>
        update.Attributes.TryGetValue("supported_features", out var sf) && sf is not null
        && (Convert.ToInt64(sf) & UpdateFeatureInstall) != 0;

    private int _instanceInfoRefreshToken;

    private async Task RefreshInstanceInfoAsync()
    {
        var myToken = ++_instanceInfoRefreshToken;
        var card = InstanceInfoCard;

        if (HaSession.Client is not { } client)
        {
            card.IsVisible = false;
            return;
        }

        // Core version needs no round trip at all (HaVersion is cached from the connection
        // handshake) — show the card immediately with just that row instead of waiting on
        // system_health/info and the Supervisor-only calls, which can be slow, or fail outright
        // on a non-admin account or a Core/Container install with no Supervisor. Previously the
        // whole card stayed hidden until every one of those calls resolved, so a single slow or
        // failing piece hid a Core version that was available instantly.
        card.Items.Clear();
        card.IsVisible = true;
        AddInstanceInfoRow(card, Loc.Instance.Tr("Instance.Core"), client.HaVersion);

        HaInstanceInfo info;
        try
        {
            // system_health/info runs a health check across every loaded integration, some of
            // which make their own network calls (connectivity checks, cloud status, etc.) — a
            // real instance can easily take several seconds to answer, not just a hang. Since
            // Core is already showing and this no longer risks blocking Updates (sequential,
            // not concurrent — see RefreshUpdatesThenInstanceInfoAsync), there's little cost to
            // giving it a generous cap rather than cutting it off too early.
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            info = await client.GetInstanceInfoAsync(cts.Token);
        }
        catch (Exception ex)
        {
            Log.Swallowed(ex);
            return; // Core row (already shown) stands on its own; the rest just isn't available
        }

        if (myToken != _instanceInfoRefreshToken) return; // superseded by a later call while we were awaiting

        // Inserted above the already-shown Core row so the final order reads Installation
        // Method, Core, Supervisor, Operating System — matching HA's own About page — even
        // though Core was added first (synchronously, before this async fetch resolved).
        AddInstanceInfoRow(card, Loc.Instance.Tr("Instance.InstallationMethod"), info.InstallationType, index: 0);
        AddInstanceInfoRow(card, Loc.Instance.Tr("Instance.Supervisor"), info.SupervisorVersion);
        AddInstanceInfoRow(card, Loc.Instance.Tr("Instance.OperatingSystem"), info.OsVersion);
    }

    private static void AddInstanceInfoRow(FASettingsExpander card, string label, string? value, int? index = null)
    {
        if (value is null) return; // e.g. Supervisor/OS don't exist on Core or Container installs

        var row = new FASettingsExpanderItem { Content = label, Footer = new TextBlock { Text = value, Classes = { "bodyStrong" } } };

        if (index is { } i) card.Items.Insert(i, row);
        else card.Items.Add(row);
    }

    /// <summary>Shows either the "connected to X" summary or the sign-in form, depending on live connection state.</summary>
    private void UpdateConnectionUi()
    {
        var isConnected = HaSession.Client is not null && HaSession.Credentials is not null;

        ConnectedPanel.IsVisible = isConnected;
        SignInPanel.IsVisible = !isConnected;
        CancelSwitchButton.IsVisible = false;

        if (isConnected)
        {
            ConnectedPanel.Header = Loc.Instance.Tr("Connection.ConnectedTo", HaSession.Credentials!.BaseUrl);
        }
        else
        {
            BaseUrlBox.Text = string.Empty;
            StatusBar.IsOpen = false;
            LoginButton.IsEnabled = true;
        }
    }

    // Matches BaseUrlBox's watermark — if the user hits sign-in without typing a URL,
    // assume the common local mDNS address rather than blocking on an empty field.
    private const string DefaultBaseUrl = "http://homeassistant.local:8123";

    private async void OnLoginClicked(object? sender, RoutedEventArgs e)
    {
        var button = LoginButton;
        var baseUrl = BaseUrlBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(baseUrl)) baseUrl = DefaultBaseUrl;

        button.IsEnabled = false;
        ShowStatus(Loc.Instance.Tr("Connection.OpeningBrowser"), FAInfoBarSeverity.Informational);

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var credentials = await HaOAuthLogin.LoginAsync(baseUrl, cts.Token);

            ShowStatus(Loc.Instance.Tr("Connection.Connecting"), FAInfoBarSeverity.Informational);
            await HaSession.ConnectWithOAuthAsync(credentials);
            // UpdateConnectionUi() runs via the ConnectionChanged event this raises.
        }
        catch (OperationCanceledException)
        {
            ShowStatus(Loc.Instance.Tr("Connection.SignInTimedOut"), FAInfoBarSeverity.Error);
            button.IsEnabled = true;
        }
        catch (Exception ex)
        {
            ShowStatus(Loc.Instance.Tr("Connection.SignInFailed", ex.Message), FAInfoBarSeverity.Error);
            button.IsEnabled = true;
        }
    }

    private void ShowStatus(string message, FAInfoBarSeverity severity)
    {
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.IsOpen = true;
    }

    private async void OnSwitchInstanceClicked(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmAsync("Connection.SwitchConfirmTitle", "Connection.SwitchConfirmMessage", "Connection.SwitchInstance")) return;

        ConnectedPanel.IsVisible = false;
        SignInPanel.IsVisible = true;
        CancelSwitchButton.IsVisible = true;
        BaseUrlBox.Text = HaSession.Credentials?.BaseUrl ?? string.Empty;
    }

    private void OnCancelSwitchClicked(object? sender, RoutedEventArgs e) => UpdateConnectionUi();

    private async void OnSignOutClicked(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmAsync("Connection.SignOutConfirmTitle", "Connection.SignOutConfirmMessage", "Connection.SignOut")) return;

        await HaSession.SignOutAsync();
        // UpdateConnectionUi() runs via the ConnectionChanged event this raises.
    }

    private async Task<bool> ConfirmAsync(string titleKey, string messageKey, string actionKey)
    {
        if (TopLevel.GetTopLevel(this) is not Window window) return false;

        var dialog = new FAContentDialog
        {
            Title = Loc.Instance.Tr(titleKey),
            Content = new TextBlock { Text = Loc.Instance.Tr(messageKey), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = Loc.Instance.Tr(actionKey),
            CloseButtonText = Loc.Instance.Tr("Connection.Cancel"),
            DefaultButton = FAContentDialogButton.Close,
        };
        return await dialog.ShowAsync(window) == FAContentDialogResult.Primary;
    }
}
