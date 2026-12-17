using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using VStoVSC.View;

namespace VStoVSC.Util;

/// <summary>
/// メッセージボックス表示を一元管理するサービスクラス (表示は <see cref="MessageDialog"/>)
/// </summary>
public static class MessageService
{
    internal static async Task<Window?> GetActiveWindowAsync()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        if (Dispatcher.UIThread.CheckAccess())
            return GetActiveWindowInternal(desktop);

        return await Dispatcher.UIThread.InvokeAsync(() => GetActiveWindowInternal(desktop));
    }

    private static Window? GetActiveWindowInternal(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var activeWindow = desktop.Windows.FirstOrDefault(w => w.IsActive && w.IsVisible);
        if (activeWindow != null) return activeWindow;
        var lastVisibleWindow = desktop.Windows.LastOrDefault(w => w.IsVisible);
        if (lastVisibleWindow != null) return lastVisibleWindow;
        return desktop.MainWindow;
    }

    private static async Task ShowMessageAsync(string message, string title, string kind, LogLevel logLevel = LogLevel.Info)
    {
        Logger.Log($"{kind}メッセージ表示: {title} - {message}", logLevel);
        var window = await GetActiveWindowAsync();
        await ShowDialogAsync(new MessageDialog(title, message, isQuestion: false), window);
    }

    /// <summary>
    /// 親があればモーダル、無ければ単独の窓として表示し、閉じられるまで待つ。「はい」で閉じた場合だけ true。
    /// </summary>
    private static async Task<bool> ShowDialogAsync(MessageDialog dialog, Window? owner)
    {
        if (owner != null)
            return await dialog.ShowDialog<bool>(owner);

        var closed = new TaskCompletionSource();
        dialog.Closed += (_, _) => closed.TrySetResult();
        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.Show();
        await closed.Task;
        return dialog.Confirmed;
    }

    public static Task ShowError(string message, string? title = null)
        => ShowMessageAsync(message, title ?? App.Text("Dialog.Error"), "Error", LogLevel.Error);

    public static Task ShowInfo(string message, string? title = null)
        => ShowMessageAsync(message, title ?? App.Text("Dialog.Info"), "Info");

    public static Task ShowWarning(string message, string? title = null)
        => ShowMessageAsync(message, title ?? App.Text("Dialog.Warning"), "Warning", LogLevel.Warning);

    public static async Task ShowException(string context, Exception ex, string? title = null)
    {
        Logger.LogException(context, ex);
        var message = $"{context}\n\n{ex.Message}";
        title ??= App.Text("Dialog.Error");
        var window = await GetActiveWindowAsync();
        await ShowDialogAsync(new MessageDialog(title, message, isQuestion: false), window);
    }

    public static Task ShowSuccess(string message, string? title = null)
        => ShowMessageAsync(message, title ?? App.Text("Dialog.Completed"), "Success");

    /// <summary>
    /// はい/いいえの確認ダイアログを表示する
    /// </summary>
    public static async Task<bool> ShowYesNoQuestionAsync(string message, string title, Window? parentWindow = null)
    {
        parentWindow ??= await GetActiveWindowAsync();
        return await ShowDialogAsync(new MessageDialog(title, message, isQuestion: true), parentWindow);
    }
}
