using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Snug.Models;

namespace Snug.Storage;

/// <summary>
/// Один JSON-файл в AppData. Формат читаемый и правится руками —
/// это же и есть экспорт данных: копируешь файл и всё унёс с собой.
/// </summary>
public sealed class JsonTodoStore : ITodoStore
{
    /// <summary>Пишется в файл, чтобы будущие версии узнали старый формат.</summary>
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Без этого всё нелатинское уезжает в файл как Пр — формально
        // верно, но читать нельзя. «Unsafe» здесь про вставку JSON в HTML,
        // а файл в AppData никуда не вставляется.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path;
    private readonly string _folder;

    public JsonTodoStore(string? path = null)
    {
        _path = path ?? DefaultPath();
        _folder = Path.GetDirectoryName(_path)!;
    }

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Snug",
        "entries.json");

    public IReadOnlyList<Entry> Load()
    {
        if (!File.Exists(_path))
            return Array.Empty<Entry>();

        try
        {
            var file = JsonSerializer.Deserialize<StoreFile>(File.ReadAllText(_path), Options);
            return file?.Entries ?? Array.Empty<Entry>();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Файл нечитаем. Молча начать с пустого списка нельзя — следующее же
            // сохранение затрёт чужие записи, поэтому сначала уводим файл в сторону.
            Quarantine();
            return Array.Empty<Entry>();
        }
    }

    public void Save(IReadOnlyList<Entry> entries)
    {
        Directory.CreateDirectory(_folder);

        var json = JsonSerializer.Serialize(
            new StoreFile { Version = CurrentVersion, Entries = entries },
            Options);

        // Пишем рядом и подменяем одним движением: если свет погаснет посередине,
        // пострадает временный файл, а не тот, в котором лежат все записи.
        var temp = _path + ".tmp";
        File.WriteAllText(temp, json);

        if (File.Exists(_path))
            File.Replace(temp, _path, null);
        else
            File.Move(temp, _path);
    }

    private void Quarantine()
    {
        try
        {
            var broken = Path.Combine(
                _folder,
                $"entries.broken-{DateTime.Now:yyyyMMdd-HHmmss}.json");

            File.Move(_path, broken);
        }
        catch (IOException)
        {
            // Не вышло — значит, файл занят. Терять из-за этого запуск приложения незачем.
        }
    }

    /// <summary>Обёртка нужна только ради номера версии рядом с записями.</summary>
    private sealed class StoreFile
    {
        public int Version { get; init; }

        public IReadOnlyList<Entry> Entries { get; init; } = Array.Empty<Entry>();
    }
}
