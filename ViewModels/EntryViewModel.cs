using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Snug.Models;

namespace Snug.ViewModels;

/// <summary>
/// Обёртка вокруг <see cref="Entry"/> для списков. Сама запись неизменяемая,
/// любое изменение — это новый экземпляр через <c>with</c>.
/// </summary>
public partial class EntryViewModel : ObservableObject
{
    /// <summary>Сколько символов показываем серым под заголовком.</summary>
    private const int PreviewLength = 100;

    [ObservableProperty]
    private Entry _model;

    /// <summary>Дальше этого расстояния плашки уже не уменьшаются.</summary>
    public const int FarRank = 2;

    /// <summary>
    /// Насколько запись далеко от выбранной в шторке: 0 — сама выбранная,
    /// 1 — соседняя, 2 — и дальше. Отсюда берётся размер плашки:
    /// размер и есть отметка выбора, отдельной рамки для этого нет.
    /// </summary>
    [ObservableProperty]
    private int _rank = FarRank;

    public EntryViewModel(Entry model) => _model = model;

    /// <summary>Первая строка текста. Отдельного поля «название» нет и не будет.</summary>
    public string Title
    {
        get
        {
            var text = Model.Text.Trim();
            var end = text.IndexOf('\n');
            var title = end < 0 ? text : text[..end].TrimEnd();
            return title.Length == 0 ? "Untitled" : title;
        }
    }

    /// <summary>Остальной текст, сплющенный в одну серую строку под заголовком.</summary>
    public string Preview
    {
        get
        {
            var text = Model.Text.Trim();
            var start = text.IndexOf('\n');
            if (start < 0)
                return string.Empty;

            var rest = text[(start + 1)..].Replace('\r', ' ').Replace('\n', ' ').Trim();
            while (rest.Contains("  ", StringComparison.Ordinal))
                rest = rest.Replace("  ", " ", StringComparison.Ordinal);

            return rest.Length <= PreviewLength
                ? rest
                : string.Concat(rest.AsSpan(0, PreviewLength).TrimEnd(), "…");
        }
    }

    public bool HasPreview => Preview.Length > 0;

    /// <summary>Весь текст записи, как он написан — для предпросмотра в шторке.</summary>
    public string Body => Model.Text.Trim();

    /// <summary>
    /// Есть ли что показывать сверх плашки. Однострочная запись на плашке видна
    /// целиком, и предпросмотр только повторил бы её, дёрнув шторку по высоте.
    /// </summary>
    public bool HasBody => Body.Contains('\n');

    public bool IsFocused => Rank == 0;

    public bool IsNear => Rank == 1;

    /// <summary>Серое превью показываем только у выбранной записи, иначе шторка распухает.</summary>
    public bool ShowPreview => HasPreview && IsFocused;

    partial void OnRankChanged(int value)
    {
        OnPropertyChanged(nameof(IsFocused));
        OnPropertyChanged(nameof(IsNear));
        OnPropertyChanged(nameof(ShowPreview));
    }

    public bool IsDone
    {
        get => Model.IsDone;
        set
        {
            if (value == Model.IsDone)
                return;

            Model = Model with { CompletedAt = value ? DateTime.Now : null };

            // Оповещаем отсюда, а не из OnModelChanged: там это срабатывало бы
            // и на правку текста, а список слушает именно IsDone и на каждое
            // такое оповещение перестраивается — вместе с полем, в котором печатают.
            OnPropertyChanged();
        }
    }

    public string Text
    {
        get => Model.Text;
        set
        {
            if (value == Model.Text)
                return;

            Model = Model with { Text = value };
        }
    }

    // Только то, что видно и вычисляется из текста. Обратно в поле ввода
    // ничего не отправляем — источник правки и так знает, что он написал.
    partial void OnModelChanged(Entry value)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Preview));
        OnPropertyChanged(nameof(HasPreview));
        OnPropertyChanged(nameof(ShowPreview));
        OnPropertyChanged(nameof(Body));
        OnPropertyChanged(nameof(HasBody));
    }
}
