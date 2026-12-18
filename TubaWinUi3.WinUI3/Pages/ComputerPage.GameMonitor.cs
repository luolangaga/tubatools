using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace TubaWinUi3.Pages;

public sealed partial class ComputerPage
{
    private sealed class MonitorView : Grid
    {
        private readonly Image _image = new() { Stretch = Stretch.Uniform };
        private readonly Button _edit;

        internal MonitorView(Action edit)
        {
            _edit = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Content = new TextBlock { Text = Caption("EditGameLayout"), TextWrapping = TextWrapping.Wrap }
            };
            _edit.Click += (_, _) => edit();
            Children.Add(_image);
            Children.Add(_edit);
        }

        internal void Show(WriteableBitmap? frame, bool error = false)
        {
            _image.Source = frame;
            _edit.Visibility = frame == null ? Visibility.Visible : Visibility.Collapsed;
            if (frame == null) ((TextBlock)_edit.Content).Text = Caption(error ? "GameLayoutError" : "EditGameLayout");
        }
    }

    // Copies and the expanded view share one frame and one chart history on this board.
    private readonly Dictionary<string, MonitorView> _gameCards = [];
    private MonitorView? _gameDetail;
    private WriteableBitmap? _gameFrame;

    private MonitorView GameCard(string id, bool expanded = false)
    {
        var view = new MonitorView(() => _ = LaunchAsync("game-monitor"));
        view.Show(_gameFrame);
        if (!expanded) _gameCards[id] = view;
        return view;
    }

    private async Task UpdateGameFrameAsync(GameOverlayWindow.CardRenderer renderer, Models.MonitorSample? sample, CancellationToken token)
    {
        try
        {
            var pixels = renderer.Empty ? null : await Task.Run(() => renderer.Render(sample), token);
            while ((_opening || _closingDetail) && !token.IsCancellationRequested) await Task.Delay(50, token);
            if (!token.IsCancellationRequested && !PauseSampling()) PresentGameFrame(renderer, pixels);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            if (!token.IsCancellationRequested) SetGameFrame(null, true);
        }
    }

    private void PresentGameFrame(GameOverlayWindow.CardRenderer renderer, byte[]? pixels)
    {
        if (renderer.Empty)
        {
            if (_gameFrame != null) SetGameFrame(null);
            return;
        }
        if (pixels == null) return;
        var frame = _gameFrame;
        if (frame == null || frame.PixelWidth != renderer.Width || frame.PixelHeight != renderer.Height)
            frame = new WriteableBitmap(renderer.Width, renderer.Height);
        using (var stream = frame.PixelBuffer.AsStream()) stream.Write(pixels);
        frame.Invalidate();
        if (frame != _gameFrame) SetGameFrame(frame);
    }

    private void SetGameFrame(WriteableBitmap? frame, bool error = false)
    {
        _gameFrame = frame;
        foreach (var view in _gameCards.Values) view.Show(frame, error);
        _gameDetail?.Show(frame, error);
    }
}
