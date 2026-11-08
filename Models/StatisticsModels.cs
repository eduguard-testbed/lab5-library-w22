namespace Library.Models;

/// <summary>
/// Елемент рейтингу популярності книги.
/// </summary>
public record VolumePopularity(Book Book, int RentalTotal);

/// <summary>
/// Інформація про читача з простроченими книгами та нарахованим штрафом.
/// </summary>
public record LateMemberInfo(Reader Reader, int LateVolumesTotal, decimal SumPenalty);

/// <summary>
/// Кількість видач за конкретний місяць року.
/// </summary>
public record MonthlyRentalStat(int Month, string MonthLabel, int RentalTotal);
