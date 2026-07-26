using System.Collections.Generic;
using Snug.Models;

namespace Snug.Storage;

/// <summary>
/// Всё хранилище приложения. Записей мало, и они всегда нужны целиком,
/// поэтому файл читается и пишется целиком — отдельных операций
/// «добавить» и «удалить» здесь сознательно нет.
/// </summary>
public interface ITodoStore
{
    IReadOnlyList<Entry> Load();

    void Save(IReadOnlyList<Entry> entries);
}
