using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Services;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private const string HintDismissedKey = "Computer.ResidentHintDismissed";
    private bool _syncHint, _boardHidden;
    private bool _hintLoaded;
    private int _loginQuery;
    private bool _changingLogin;

    private async Task ReadLoginStateAsync()
    {
        int query = ++_loginQuery;
        LoginSwitch.IsEnabled = false;
        try
        {
            var status = await AutoStartService.QueryAsync();
            if (query != _loginQuery || !IsLoaded || _changingLogin) return;
            _syncHint = true;
            LoginSwitch.IsOn = status.State == AutoStartState.On;
            if (status.State == AutoStartState.Error && status.Detail != null)
                ShowStatus(Caption("LoginSwitch"), status.Detail, InfoBarSeverity.Warning);
        }
        catch (Exception ex)
        {
            if (query == _loginQuery && IsLoaded) ShowStatus(Caption("LoginSwitch"), ex.Message, InfoBarSeverity.Warning);
        }
        finally
        {
            if (query == _loginQuery)
            {
                _syncHint = false;
                LoginSwitch.IsEnabled = true;
            }
        }
    }

    private void RefreshResidentHint()
    {
        if (_pin != null || !IsLoaded) return;
        if (AppSettings.GetBool(HintDismissedKey, false))
        {
            if (_hintLoaded) ResidentHint.Visibility = Visibility.Collapsed;
            return;
        }
        _syncHint = true;
        try
        {
            if (!_hintLoaded)
            {
                AutoStartService.MigrateLegacySettings();
                FindName("ResidentHint");
                _hintLoaded = true;
            }
            ResidentHint.Visibility = Visibility.Visible;
            ResidentTitle.Text = Caption("ResidentTitle");
            ResidentDescription.Text = Caption("ResidentDescription");
            LoginSwitch.Header = Caption("LoginSwitch");
            TraySwitch.Header = Caption("TraySwitch");
            if (!_changingLogin) _ = ReadLoginStateAsync();
            TraySwitch.IsOn = CloseToTrayService.IsEnabled;
            AutomationProperties.SetName(DismissHint, Caption("DismissHint"));
            ToolTipService.SetToolTip(DismissHint, Caption("DismissHint"));
        }
        finally { _syncHint = false; }
    }

    private void HintSizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool compact = e.NewSize.Width < 650;
        Grid.SetRow(ResidentOptions, compact ? 1 : 0);
        Grid.SetColumn(ResidentOptions, compact ? 0 : 1);
        Grid.SetColumnSpan(ResidentOptions, compact ? 3 : 1);
        ResidentOptions.Orientation = e.NewSize.Width < 245 ? Orientation.Vertical : Orientation.Horizontal;
        ResidentOptions.Margin = new Thickness(0, compact ? 10 : 0, 0, 0);
    }

    private void DismissHint_Click(object sender, RoutedEventArgs e)
    {
        ResidentHint.Visibility = Visibility.Collapsed;
        AppSettings.Set(HintDismissedKey, true);
    }

    private async void LoginSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_syncHint || !_hintLoaded || _changingLogin) return;
        _changingLogin = true;
        ++_loginQuery;
        LoginSwitch.IsEnabled = false;
        try
        {
            var result = await AutoStartService.SetEnabledAsync(LoginSwitch.IsOn);
            if (!result.Success) ShowStatus(Caption("LoginSwitch"), result.Message, InfoBarSeverity.Error);
        }
        catch (Exception ex) { ShowStatus(Caption("LoginSwitch"), ex.Message, InfoBarSeverity.Error); }
        finally
        {
            _changingLogin = false;
            if (IsLoaded) RefreshResidentHint();
        }
    }

    private void TraySwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_syncHint && _hintLoaded) CloseToTrayService.SetEnabled(TraySwitch.IsOn);
    }

    // The host and pinned widgets have independent lifetimes. Keep chart samples and
    // in-progress file scans, but stop producing UI data for the hidden board.
    internal void SetBoardHidden(bool hidden)
    {
        if (_pin != null || _boardHidden == hidden) return;
        _boardHidden = hidden;
        RefreshLiquidText();
        if (hidden)
        {
            CancelWidgetGuideVisit();
            StopSampling();
            EndDrag(false);
            CloseDetail(false);
            return;
        }
        if (!IsLoaded) return;
        if (_releasedBoard)
        {
            _releasedBoard = false;
            SetWallpaper(AppSettings.Get("Computer.Image"));
            _ = LoadLinksAsync();
        }
        else RefreshShortcuts();
        StartBoard();
        QueueWidgetGuide();
    }

    private bool _releasedBoard;

    internal void ReleaseHiddenBoard()
    {
        if (!_boardHidden || _releasedBoard || _pin != null) return;
        _releasedBoard = true;
        DashboardBackdropPlane.Background = null;
        foreach (var grid in _links.Values)
        {
            grid.Children.Clear();
            grid.Tag = null;
        }
        _catalog = null;
        _toolsByPath.Clear();
    }

    internal static bool DesktopInMotion => _openDesktopWidget != null || _desktopDragging;
    private static bool _desktopDragging;
}
