using System;
using System.Text.Json.Serialization;

namespace Snug.Models;

/// <summary>
/// Единственная сущность приложения. Заметка и задача — это она же:
/// задача — это запись, у которой однажды нажали кружок.
/// Тип нигде не хранится и не выбирается, он выводится из заполненных полей.
/// </summary>
public record Entry(
    Guid Id,
    string Text,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime? ArchivedAt)
{
    public static Entry New(string text) =>
        new(Guid.NewGuid(), text, DateTime.Now, null, null);

    // Выводятся из полей выше, поэтому в файле им делать нечего:
    // иначе состояние хранилось бы дважды и однажды разошлось бы.
    [JsonIgnore]
    public bool IsDone => CompletedAt is not null;

    [JsonIgnore]
    public bool IsArchived => ArchivedAt is not null;
}
