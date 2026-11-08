using Library.Models;

namespace Library.Services;

/// <summary>
/// Сервіс аналітики та статистики бібліотеки на основі LINQ.
/// </summary>
public class SummaryManager
{
    private static readonly string[] MyUkrainianMonths =
    {
        "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
    };

    private readonly ILibraryService _libraryManager;

    public SummaryManager(ILibraryService libraryManager)
    {
        _libraryManager = libraryManager ?? throw new ArgumentNullException(nameof(libraryManager));
    }

    /// <summary>
    /// Повертає топ-N найпопулярніших книг за загальною кількістю видач.
    /// </summary>
    public IReadOnlyList<VolumePopularity> FetchTopPopularVolumes(int topTotal = 5)
    {
        if (topTotal <= 0)
        {
            return Array.Empty<VolumePopularity>();
        }

        var volumesByCode = _libraryManager.FetchAllVolumes()
            .ToDictionary(bx => bx.Isbn, StringComparer.OrdinalIgnoreCase);

        return _libraryManager.FetchAllRentals()
            .GroupBy(lx => lx.Isbn, StringComparer.OrdinalIgnoreCase)
            .Where(gx => volumesByCode.ContainsKey(gx.Key))
            .Select(gx => new VolumePopularity(volumesByCode[gx.Key], gx.Count()))
            .OrderByDescending(entry => entry.RentalTotal)
            .ThenBy(entry => entry.Book.Title, StringComparer.CurrentCultureIgnoreCase)
            .Take(topTotal)
            .ToList();
    }

    /// <summary>
    /// Повертає читачів із простроченими активними книгами та сумою нарахованого штрафу.
    /// </summary>
    public IReadOnlyList<LateMemberInfo> FetchLateMembers(DateTime asOfVal)
    {
        var membersByTicket = _libraryManager.FetchAllMembers()
            .ToDictionary(rx => rx.CardNumber);

        return _libraryManager.FetchActiveRentals()
            .Where(lx => lx.FetchLateDayCount(asOfVal) > 0)
            .GroupBy(lx => lx.CardNumber)
            .Where(gx => membersByTicket.ContainsKey(gx.Key))
            .Select(gx =>
            {
                var sumPenalty = gx.Sum(lx => lx.FetchLateDayCount(asOfVal) * LibraryManager.DailyPenaltyUah);
                return new LateMemberInfo(membersByTicket[gx.Key], gx.Count(), sumPenalty);
            })
            .OrderByDescending(infoVal => infoVal.SumPenalty)
            .ThenBy(infoVal => infoVal.Reader.FullName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Обчислює середню тривалість видачі у днях для повернених книг.
    /// </summary>
    public double FetchAverageRentalDurationDayCount()
    {
        var givenBackRentals = _libraryManager.FetchAllRentals()
            .Where(lx => lx.ReturnedAt.HasValue)
            .ToList();

        if (givenBackRentals.Count == 0)
        {
            return 0.0;
        }

        return givenBackRentals.Average(lx => Math.Max(0.0, (lx.ReturnedAt!.Value - lx.IssuedAt).TotalDays));
    }

    /// <summary>
    /// Повертає кількість видач за кожен місяць вказаного року.
    /// </summary>
    public IReadOnlyList<MonthlyRentalStat> FetchMonthlyRentalCounts(int yr)
    {
        var countsByMonthVal = _libraryManager.FetchAllRentals()
            .Where(lx => lx.IssuedAt.Year == yr)
            .GroupBy(lx => lx.IssuedAt.Month)
            .ToDictionary(gx => gx.Key, gx => gx.Count());

        return Enumerable.Range(1, 12)
            .Select(monthVal => new MonthlyRentalStat(
                monthVal,
                MyUkrainianMonths[monthVal - 1],
                countsByMonthVal.GetValueOrDefault(monthVal, 0)))
            .ToList();
    }
}
