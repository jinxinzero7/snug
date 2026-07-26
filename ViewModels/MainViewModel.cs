using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Snug.Models;
using Snug.Storage;

namespace Snug.ViewModels;

/// <summary>
/// Одна модель на оба окна: и шторка, и редактор смотрят в один и тот же набор записей,
/// поэтому созданное в одном месте немедленно видно в другом.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    /// <summary>Сколько плашек видно в шторке одновременно.</summary>
    private const int LauncherSlots = 5;

    /// <summary>
    /// Докуда шторка пускает крутить колесо. Дальше — поиском, а не листанием:
    /// заодно это держит ленту небольшой, сколько бы записей ни накопилось.
    /// </summary>
    private const int LauncherDepth = 60;

    /// <summary>Сколько ждать после последнего изменения, прежде чем писать файл.</summary>
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>Все записи, включая скрытые фильтром. Порядок здесь не важен.</summary>
    private readonly List<EntryViewModel> _all = new();

    private readonly ITodoStore _store;
    private readonly DispatcherTimer _save;
    private bool _dirty;

    /// <summary>Лента шторки: всё, что подходит под запрос, до <see cref="LauncherDepth"/>.</summary>
    public ObservableCollection<EntryViewModel> Strip { get; } = new();

    /// <summary>Список редактора: всё, что не в архиве, без фильтра.</summary>
    public ObservableCollection<EntryViewModel> Library { get; } = new();

    /// <summary>
    /// Одно поле на всё приложение. Пока печатаешь — фильтрует список,
    /// Enter — превращает набранное в запись.
    /// </summary>
    [ObservableProperty]
    private string _query = string.Empty;

    /// <summary>Какая запись в ленте выбрана. Это единственная отметка выбора.</summary>
    [ObservableProperty]
    private int _cursor;

    /// <summary>
    /// Первая видимая плашка ленты. Меняется только прокруткой — колесом и
    /// стрелками. Наведение мыши двигает <see cref="Cursor"/> и сюда не лезет:
    /// иначе выбор под курсором утягивал бы ленту, под курсор приезжала бы
    /// следующая плашка, и список листался бы сам собой от одного лишь наведения.
    /// </summary>
    [ObservableProperty]
    private int _offset;

    /// <summary>Запись, открытая в редакторе.</summary>
    [ObservableProperty]
    private EntryViewModel? _selected;

    /// <summary>
    /// Запись, которую шторка показывает целиком, когда на ней задержали мышь.
    /// Заглянуть в заметку, не уходя из шторки, — а значит, и не теряя набранного.
    /// </summary>
    [ObservableProperty]
    private EntryViewModel? _peek;

    public MainViewModel(ITodoStore store)
    {
        _store = store;

        _save = new DispatcherTimer { Interval = SaveDelay };
        _save.Tick += (_, _) => Flush();

        foreach (var entry in _store.Load())
            Add(entry);

        RebuildStrip();
        RebuildLibrary();
    }

    public bool IsEmpty => Strip.Count == 0;

    public bool HasQuery => Query.Trim().Length > 0;

    public bool HasSelection => Selected is not null;

    public bool HasPeek => Peek is not null;

    /// <summary>Выбранная в шторке запись.</summary>
    public EntryViewModel? Focused =>
        Cursor >= 0 && Cursor < Strip.Count ? Strip[Cursor] : null;

    public string EmptyHint => HasQuery
        ? "Press Enter to write this down"
        : "Nothing here yet";

    // Набор записей от поиска не меняется, поэтому список редактора не трогаем:
    // иначе каждая буква в шторке сбрасывала бы выделение в соседнем окне.
    partial void OnQueryChanged(string value)
    {
        RebuildStrip();
        OnPropertyChanged(nameof(HasQuery));
        OnPropertyChanged(nameof(EmptyHint));
    }

    partial void OnCursorChanged(int value) => Refocus();

    partial void OnSelectedChanged(EntryViewModel? value) => OnPropertyChanged(nameof(HasSelection));

    partial void OnPeekChanged(EntryViewModel? value) => OnPropertyChanged(nameof(HasPeek));

    /// <summary>Колесо и стрелки двигают выбор, и лента едет следом за ним.</summary>
    public void Move(int delta)
    {
        Cursor = Clamp(Cursor + delta);
        Scroll();
    }

    /// <summary>
    /// Мышь наведена на плашку: выбор переезжает на неё целиком, а лента
    /// остаётся стоять. Наводить можно только на видимое, так что выбор
    /// из окна не выпадет, и листать мышью, просто держа её на месте, нельзя.
    /// </summary>
    public void Focus(EntryViewModel entry)
    {
        var index = Strip.IndexOf(entry);
        if (index >= 0)
            Cursor = index;
    }

    /// <summary>Шторку открыли заново: пустое поле и самая свежая запись под выбором.</summary>
    public void Reset()
    {
        Query = string.Empty; // если поле не было пустым, лента перестроится отсюда
        Rewind();
    }

    private int Clamp(int index) => Math.Clamp(index, 0, Math.Max(0, Strip.Count - 1));

    /// <summary>Выбор на самую свежую запись, лента в начало.</summary>
    private void Rewind()
    {
        Cursor = 0;
        Offset = 0;
        Peek = null; // показанная запись могла только что уйти из ленты
        Refocus();
    }

    /// <summary>
    /// Подтянуть ленту так, чтобы выбор снова стоял на третьей из пяти позиций.
    /// У начала и конца списка подтягивать некуда — и тогда сам собой получается
    /// второй режим, в котором едет выбор, а лента стоит.
    /// </summary>
    private void Scroll()
    {
        var middle = LauncherSlots / 2; // третья плашка, то есть индекс 2
        var tail = Math.Max(0, Strip.Count - LauncherSlots);

        Offset = Math.Clamp(Cursor - middle, 0, tail);
    }

    /// <summary>Раздаёт плашкам расстояние до выбранной: из него берётся размер.</summary>
    private void Refocus()
    {
        for (var i = 0; i < Strip.Count; i++)
            Strip[i].Rank = Math.Min(Math.Abs(i - Cursor), EntryViewModel.FarRank);

        OnPropertyChanged(nameof(Focused));
    }

    /// <summary>Enter в поле ввода: набранное становится записью.</summary>
    public EntryViewModel? Submit()
    {
        var text = Query.Trim();
        if (text.Length == 0)
            return null;

        var entry = Add(Entry.New(text));
        Query = string.Empty; // лента перестроится из OnQueryChanged
        RebuildLibrary();
        Schedule();
        return entry;
    }

    /// <summary>
    /// Отложить запись на диск. Правки идут пачками — по букве за нажатие,
    /// поэтому каждое изменение сдвигает срок, а пишем один раз, когда затихло.
    /// </summary>
    private void Schedule()
    {
        _dirty = true;
        _save.Stop();
        _save.Start();
    }

    /// <summary>Записать немедленно. Вызывается перед выходом из приложения.</summary>
    public void Flush()
    {
        _save.Stop();

        if (!_dirty)
            return;

        try
        {
            _store.Save(_all.Select(vm => vm.Model).ToList());
            _dirty = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Диск занят или недоступен. Падать из-за этого нельзя, но и считать
            // сохранённым тоже: _dirty остаётся, следующая правка попробует снова.
        }
    }

    private EntryViewModel Add(Entry entry)
    {
        var vm = new EntryViewModel(entry);
        vm.PropertyChanged += OnEntryChanged;
        _all.Add(vm);
        return vm;
    }

    private void OnEntryChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Model подменяется на любую правку — и текста, и кружка.
        if (e.PropertyName == nameof(EntryViewModel.Model))
            Schedule();

        if (e.PropertyName != nameof(EntryViewModel.IsDone))
            return;

        // Пересортировка откладывается на следующий кадр: сейчас мы внутри
        // обработчика клика по кружку, и вырывать этот кружок из дерева
        // прямо во время его собственного события — плохая идея.
        Dispatcher.UIThread.Post(() =>
        {
            RebuildStrip();
            RebuildLibrary();
        }, DispatcherPriority.Background);
    }

    private void RebuildStrip()
    {
        var query = Query.Trim();

        Fill(Strip, _all
            .Where(vm => !vm.Model.IsArchived)
            .Where(vm => query.Length == 0 ||
                         vm.Model.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)),
            LauncherDepth);

        // Список сменился под выбором — возвращаем его к самой свежей записи.
        Rewind();

        OnPropertyChanged(nameof(IsEmpty));
    }

    private void RebuildLibrary()
    {
        // Выделение в редакторе переживает перестроение списка.
        var keep = Selected;
        Fill(Library, _all.Where(vm => !vm.Model.IsArchived));
        Selected = keep is not null && Library.Contains(keep) ? keep : Library.FirstOrDefault();
    }

    /// <summary>Сделанные уезжают вниз, внутри каждой половины — свежие сверху.</summary>
    private static void Fill(
        ObservableCollection<EntryViewModel> target,
        IEnumerable<EntryViewModel> source,
        int limit = int.MaxValue)
    {
        // Ограничение — после сортировки: иначе отбор взял бы не самые свежие,
        // а те, что раньше попались в общем списке.
        var sorted = source
            .OrderBy(vm => vm.IsDone)
            .ThenByDescending(vm => vm.IsDone ? vm.Model.CompletedAt!.Value : vm.Model.CreatedAt)
            .Take(limit);

        target.Clear();
        foreach (var vm in sorted)
            target.Add(vm);
    }
}
