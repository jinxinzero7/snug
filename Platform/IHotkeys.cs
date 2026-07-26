using System;

namespace Snug.Platform;

/// <summary>
/// Глобальное сочетание клавиш. Единственное место, которое знает про
/// конкретную операционную систему, — реализация этого интерфейса.
/// </summary>
public interface IHotkeys : IDisposable
{
    /// <summary>Как сочетание называется в меню. Показывать пользователю.</summary>
    string Combination { get; }

    /// <summary>
    /// Занять сочетание. <c>false</c> означает, что его уже держит
    /// другое приложение — тогда остаётся значок в трее.
    /// </summary>
    bool Register(Action pressed);
}
