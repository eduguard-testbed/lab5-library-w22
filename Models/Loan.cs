using System.Text.Json.Serialization;

namespace Library.Models;

/// <summary>
/// Запис про видачу книги читачу.
/// </summary>
public class Loan
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    [JsonIgnore]
    public bool IsGivenBack => ReturnedAt.HasValue;

    /// <summary>
    /// Обчислює кількість днів прострочення станом на вказану дату.
    /// </summary>
    public int FetchLateDayCount(DateTime asOfVal)
    {
        var compareMoment = (ReturnedAt ?? asOfVal).Date;
        var dayCount = (compareMoment - DueAt.Date).Days;
        return dayCount > 0 ? dayCount : 0;
    }

    public override string ToString()
    {
        var statusVal = ReturnedAt.HasValue
            ? $"Повернено {ReturnedAt.Value:dd.MM.yyyy}"
            : $"До {DueAt:dd.MM.yyyy}";
        return $"#{Id} | ISBN: {Isbn} | Квиток: {CardNumber} | Видано: {IssuedAt:dd.MM.yyyy} | {statusVal}";
    }
}
