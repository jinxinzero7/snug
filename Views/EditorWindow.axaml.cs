using Avalonia.Controls;
using Avalonia.Threading;
using Snug.ViewModels;

namespace Snug.Views;

public partial class EditorWindow : Window
{
    public EditorWindow()
    {
        InitializeComponent();
    }

    /// <summary>Открыть конкретную запись и поставить курсор в конец текста.</summary>
    public void Edit(EntryViewModel entry)
    {
        if (DataContext is MainViewModel model)
            model.Selected = entry;

        Dispatcher.UIThread.Post(() =>
        {
            Page.Focus();
            Page.CaretIndex = Page.Text?.Length ?? 0;
        }, DispatcherPriority.Background);
    }
}
