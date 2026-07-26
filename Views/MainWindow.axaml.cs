using System;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Snug.ViewModels;

namespace Snug.Views;

/// <summary>
/// Шторка. Существует ровно до первого действия: записал — исчезла,
/// открыл заметку — исчезла, передумал — Esc.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Шаг ленты: высота плашки плюс просвет между плашками.</summary>
    private const double Pitch = 66;

    /// <summary>Сколько плашек видно. Столько же слотов в высоту у окна ленты.</summary>
    private const int Slots = 5;

    /// <summary>
    /// Сколько держать мышь на плашке, прежде чем раскрыть запись целиком.
    /// Меньше — раскрывалось бы у всего, мимо чего мышь просто проехала.
    /// </summary>
    private static readonly TimeSpan PeekDelay = TimeSpan.FromMilliseconds(450);

    /// <summary>Ставится владельцем окон: шторка не знает, где живёт редактор.</summary>
    public Action<EntryViewModel?>? OpenEditorRequested { get; set; }

    private readonly DispatcherTimer _peek;

    /// <summary>
    /// Где мышь была в прошлый раз. Нужно, чтобы отличить «человек повёл мышью»
    /// от «лента приехала под неподвижную мышь»: во втором случае наведение
    /// отменяло бы только что сделанную колесом прокрутку.
    /// </summary>
    private Point _pointer;

    public MainWindow()
    {
        InitializeComponent();

        _peek = new DispatcherTimer { Interval = PeekDelay };
        _peek.Tick += (_, _) => OpenPeek();

        // Ушёл фокус — значит, шторка больше не нужна.
        Deactivated += (_, _) => Hide();

        // Мышь ушла со шторки — заглядывать больше некуда.
        PointerExited += (_, _) => ClosePeek();

        DataContextChanged += (_, _) => Attach();
    }

    private MainViewModel? Model => DataContext as MainViewModel;

    private void Attach()
    {
        if (Model is not { } model)
            return;

        model.PropertyChanged += OnModelChanged;
        model.Strip.CollectionChanged += (_, _) => ResizeViewport();

        ResizeViewport();
        SnapStrip();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Offset))
            ApplyShift();
    }

    /// <summary>Показать по центру экрана с пустым полем и курсором в нём.</summary>
    public void Reveal()
    {
        Model?.Reset();

        ResizeViewport();
        SnapStrip();

        Show();
        PlaceOnScreen();
        Activate();
        Capture.Focus();

        // Высота зависит от содержимого и на момент Show() ещё не посчитана.
        Dispatcher.UIThread.Post(PlaceOnScreen, DispatcherPriority.Loaded);
    }

    /// <summary>Окно ленты ровно под то число плашек, которое есть.</summary>
    private void ResizeViewport()
    {
        var total = Model?.Strip.Count ?? 0;
        var count = Math.Min(total, Slots);

        // Последний просвет лишний: он был бы виден под нижней плашкой.
        Viewport.Height = count == 0 ? 0 : count * Pitch - 8;

        // Лента должна быть во всю свою длину, а не в высоту окна просмотра:
        // иначе она обрезается по нему ещё до сдвига, и при прокрутке снизу
        // выезжает пустота вместо следующих плашек.
        Strip.Height = total * Pitch;
    }

    private void ApplyShift()
    {
        var shift = (-(Model?.Offset ?? 0) * Pitch).ToString(CultureInfo.InvariantCulture);

        Strip.RenderTransform = TransformOperations.Parse($"translateY({shift}px)");
    }

    /// <summary>То же, но без анимации: при открытии шторке нечего доезжать.</summary>
    private void SnapStrip()
    {
        var saved = Strip.Transitions;
        Strip.Transitions = null;
        ApplyShift();
        Strip.Transitions = saved;
    }

    /// <summary>
    /// Шторка встаёт между двумя серединами: серединой окна и серединой строки
    /// ввода. По окну — лента залезает на центр экрана и оттесняет строку вверх;
    /// по строке — шторка целиком висит слишком низко. Точка между ними держит
    /// строку ввода около центра, а ленту — под ним.
    /// </summary>
    private void PlaceOnScreen()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null)
            return;

        var full = screen.Bounds;
        var free = screen.WorkingArea;

        var tall = Bounds.Height > 0 ? Bounds.Height : 320;
        var row = Capture.Bounds.Height > 0 ? Capture.Bounds.Height : 51;

        var width = (int)(Width * screen.Scaling);
        var height = (int)(tall * screen.Scaling);

        // Точка окна, которую ставим в середину экрана. Высоты спрашиваем
        // у самих элементов: они зависят от шрифта, полей и числа записей.
        var anchor = (int)((row / 2 + tall / 2) / 2 * screen.Scaling);

        // Считаем от всего экрана, а не от свободной его части: иначе панель
        // задач утягивает шторку вверх от настоящей середины. Но результат
        // прижимаем внутрь свободной части — панель может стоять и сбоку.
        var x = Math.Clamp(
            full.X + (full.Width - width) / 2,
            free.X,
            Math.Max(free.X, free.X + free.Width - width));

        var y = Math.Clamp(
            full.Y + full.Height / 2 - anchor,
            free.Y,
            Math.Max(free.Y, free.Y + free.Height - height));

        Position = new PixelPoint(x, y);
    }

    /// <summary>Колесо двигает выбор, а лента едет уже следом за ним.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        ClosePeek();
        Model?.Move(e.Delta.Y > 0 ? -1 : 1);
        e.Handled = true;
    }

    /// <summary>
    /// Раскрыть выбранную запись целиком. Не всплывающим окном, а частью самой
    /// шторки: всплывающее окно забрало бы себе фокус, а шторка на потерю
    /// фокуса закрывается — заглянуть в запись означало бы её потерять.
    /// </summary>
    private void OpenPeek()
    {
        _peek.Stop();

        if (Model is { } model)
            model.Peek = model.Focused is { HasBody: true } entry ? entry : null;
    }

    private void ClosePeek()
    {
        _peek.Stop();

        if (Model is { } model)
            model.Peek = null;
    }

    /// <summary>Мышь поехала дальше — отсчёт задержки начинается заново.</summary>
    private void RestartPeek()
    {
        ClosePeek();
        _peek.Start();
    }

    /// <summary>
    /// Наведение переносит выбор целиком, вместе с размером: два разных
    /// указателя на экране означали бы, что непонятно, что откроет Enter.
    /// Ленту при этом не трогаем — листает только колесо.
    ///
    /// Слушаем движение, а не вход в плашку: иначе выбор не переезжал бы,
    /// пока мышь остаётся внутри одной и той же плашки — а именно так и
    /// бывает, когда мышь пришла на неё снаружи окна или после прокрутки.
    /// </summary>
    private void OnCardHover(object? sender, PointerEventArgs e)
    {
        var point = e.GetPosition(this);
        if (point == _pointer)
            return; // мышь стоит: это лента приехала под неё, а не наоборот

        _pointer = point;

        if (sender is Control { DataContext: EntryViewModel entry })
            Model?.Focus(entry);

        RestartPeek();
    }

    private void OnCaptureKeyDown(object? sender, KeyEventArgs e)
    {
        if (Model is not { } model)
            return;

        switch (e.Key)
        {
            // Пустое поле — Enter открывает выбранную запись.
            // Что-то набрано — Enter превращает набранное в новую.
            case Key.Enter when !model.HasQuery:
                if (model.Focused is { } focused)
                {
                    OpenEditorRequested?.Invoke(focused);
                    Hide();
                }
                e.Handled = true;
                break;

            case Key.Enter:
                var created = model.Submit();
                if (created is null)
                    break;

                // Shift+Enter — длинная мысль: сразу открываем её в редакторе.
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                    OpenEditorRequested?.Invoke(created);

                Hide();
                e.Handled = true;
                break;

            case Key.Down:
                ClosePeek();
                model.Move(1);
                e.Handled = true;
                break;

            case Key.Up:
                ClosePeek();
                model.Move(-1);
                e.Handled = true;
                break;

            case Key.Escape:
                Hide();
                e.Handled = true;
                break;
        }
    }

    /// <summary>Клик по плашке открывает запись в редакторе и убирает шторку.</summary>
    private void OnCardPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: EntryViewModel entry })
            return;

        OpenEditorRequested?.Invoke(entry);
        Hide();
    }
}
