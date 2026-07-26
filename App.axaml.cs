using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using System.Linq;
using Avalonia.Markup.Xaml;
using Snug.Platform;
using Snug.Storage;
using Snug.ViewModels;
using Snug.Views;

namespace Snug;

/// <summary>
/// Владелец окон. Оба окна создаются один раз и дальше только показываются
/// и прячутся — закрытие окна не завершает приложение, оно продолжает жить в трее.
/// </summary>
public partial class App : Application
{
    private readonly MainViewModel _model = new(new JsonTodoStore());

    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private MainWindow? _launcher;
    private EditorWindow? _editor;
    private IHotkeys? _hotkeys;
    private bool _quitting;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;

            // Иначе закрытие последнего окна убило бы процесс вместе с треем.
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _launcher = new MainWindow
            {
                DataContext = _model,
                OpenEditorRequested = ShowEditor
            };
            HideInsteadOfClose(_launcher);

            desktop.MainWindow = _launcher;
            _launcher.Reveal();

            HookHotkey();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Занимает глобальное сочетание и пишет исход в меню трея: сочетание
    /// может держать другое приложение, и тогда об этом надо честно сказать,
    /// а не оставлять пользователя жать клавиши впустую.
    /// </summary>
    private void HookHotkey()
    {
        if (!OperatingSystem.IsWindows())
            return;

        _hotkeys = new WindowsHotkeys();
        var taken = _hotkeys.Register(ToggleLauncher);

        if (QuickCaptureItem is { } item)
            item.Header = taken
                ? $"Quick capture\t{_hotkeys.Combination}"
                : $"Quick capture\t{_hotkeys.Combination} is taken";
    }

    /// <summary>Первый пункт меню трея. Имён у пунктов нет, поэтому по месту.</summary>
    private NativeMenuItem? QuickCaptureItem =>
        TrayIcon.GetIcons(this)?.FirstOrDefault()?.Menu?.Items.FirstOrDefault() as NativeMenuItem;

    /// <summary>Тем же сочетанием шторка и убирается: нажал ещё раз — передумал.</summary>
    private void ToggleLauncher()
    {
        if (_launcher is null)
            return;

        if (_launcher.IsVisible)
            _launcher.Hide();
        else
            _launcher.Reveal();
    }

    /// <summary>Шторка: появляется по требованию, исчезает после первого же действия.</summary>
    private void ShowLauncher()
    {
        _launcher?.Reveal();
    }

    /// <summary>Редактор один на всё приложение — второй показывал бы те же записи.</summary>
    private void ShowEditor(EntryViewModel? entry)
    {
        if (_editor is null)
        {
            _editor = new EditorWindow { DataContext = _model };
            HideInsteadOfClose(_editor);
        }

        _editor.Show();
        _editor.Activate();

        if (entry is not null)
            _editor.Edit(entry);
    }

    private void HideInsteadOfClose(Window window)
    {
        window.Closing += (_, e) =>
        {
            if (_quitting)
                return;

            e.Cancel = true;
            window.Hide();
            _model.Flush();
        };
    }

    private void OnTrayClicked(object? sender, EventArgs e) => ShowLauncher();

    private void OnQuickCapture(object? sender, EventArgs e) => ShowLauncher();

    private void OnOpenSnug(object? sender, EventArgs e) => ShowEditor(null);

    private void OnQuit(object? sender, EventArgs e)
    {
        _quitting = true;
        _model.Flush(); // последняя правка могла не дождаться своей задержки
        _hotkeys?.Dispose();
        _desktop?.Shutdown();
    }
}
