using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using VStoVSC.Util;

namespace VStoVSC.View;

/// <summary>
/// 通知と「はい/いいえ」確認に使うダイアログ。
/// 戻り値が true になるのは「はい」だけで、「いいえ」・Esc・タイトルバーの × はすべて false。
/// </summary>
public partial class MessageDialog : Window
{
    /// <summary>「はい」で閉じられたときだけ true。親なしで表示した場合の戻り値に使う。</summary>
    public bool Confirmed { get; private set; }

    public MessageDialog() : this(string.Empty, string.Empty, isQuestion: false)
    {
    }

    public MessageDialog(string title, string message, bool isQuestion)
    {
        AvaloniaXamlLoader.Load(this);
        AcrylicFallbackHelper.Attach(this);

        Title = title;
        this.FindControl<TextBlock>("Caption")!.Text = title;
        this.FindControl<SelectableTextBlock>("MessageText")!.Text = message;

        var ok = this.FindControl<Button>("OkButton")!;
        var yes = this.FindControl<Button>("YesButton")!;
        var no = this.FindControl<Button>("NoButton")!;
        ok.IsVisible = !isQuestion;
        yes.IsVisible = isQuestion;
        no.IsVisible = isQuestion;
        ok.Click += (_, _) => Close(false);
        yes.Click += (_, _) =>
        {
            Confirmed = true;
            Close(true);
        };
        no.Click += (_, _) => Close(false);
        Opened += (_, _) => (isQuestion ? yes : ok).Focus();

        this.FindControl<Button>("CloseButton")!.Click += (_, _) => Close(false);
        this.FindControl<Grid>("TitleBar")!.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        };

        var surface = this.FindControl<Border>("Surface")!;
        surface.SizeChanged += (_, _) => surface.Clip = new RectangleGeometry(new Rect(surface.Bounds.Size), 14, 14);

        AddHandler(KeyDownEvent, CopyMessageOnKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>Ctrl+C で選択範囲を、未選択なら本文全体をコピーする。</summary>
    private async void CopyMessageOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.C || e.KeyModifiers != KeyModifiers.Control || Clipboard is not { } clipboard)
            return;

        e.Handled = true;
        var body = this.FindControl<SelectableTextBlock>("MessageText")!;
        var text = string.IsNullOrEmpty(body.SelectedText) ? body.Text : body.SelectedText;
        try
        {
            await clipboard.SetTextAsync(text);
        }
        catch (Exception ex)
        {
            Logger.LogException("ダイアログ本文のコピーに失敗", ex);
        }
    }
}
