using Library.Models;
using Library.Services;

namespace Library.UI;

/// <summary>
/// Консольний інтерфейс користувача з меню та перевіркою введення.
/// </summary>
public class MyLibraryConsoleUI
{
    private readonly ILibraryService _libraryManager;
    private readonly SummaryManager _summaryManager;

    public MyLibraryConsoleUI(ILibraryService libraryManager, SummaryManager summaryManager)
    {
        _libraryManager = libraryManager ?? throw new ArgumentNullException(nameof(libraryManager));
        _summaryManager = summaryManager ?? throw new ArgumentNullException(nameof(summaryManager));
    }

    public void Execute()
    {
        ExecuteScreen("=== БІБЛІОТЕКА ===", "0. Вихід", new (string Key, string MyLabel, Action MyHandler)[]
        {
            ("1", "Книги", DisplayVolumesScreen),
            ("2", "Читачі", DisplayMembersScreen),
            ("3", "Видача й повернення", DisplayRentalsScreen),
            ("4", "Пошук", DisplayFindScreen),
            ("5", "Статистика", DisplaySummaryScreen)
        }, isMainScreen: true);
    }

    private void DisplayVolumesScreen()
    {
        ExecuteScreen("--- КНИГИ ---", "0. Назад", new (string, string, Action)[]
        {
            ("1", "Переглянути всі книги", () => OutputVolumes(_libraryManager.FetchAllVolumes())),
            ("2", "Додати книгу", AppendVolumeFlow),
            ("3", "Редагувати книгу", ChangeVolumeFlow),
            ("4", "Видалити книгу", DropVolumeFlow)
        });
    }

    private void DisplayMembersScreen()
    {
        ExecuteScreen("--- ЧИТАЧІ ---", "0. Назад", new (string, string, Action)[]
        {
            ("1", "Переглянути всіх читачів", () => OutputMembers(_libraryManager.FetchAllMembers())),
            ("2", "Додати читача", AppendMemberFlow),
            ("3", "Редагувати читача", ChangeMemberFlow),
            ("4", "Видалити читача", DropMemberFlow)
        });
    }

    private void DisplayRentalsScreen()
    {
        ExecuteScreen("--- ВИДАЧА Й ПОВЕРНЕННЯ ---", "0. Назад", new (string, string, Action)[]
        {
            ("1", "Видати книгу", LendVolumeFlow),
            ("2", "Повернути книгу", GiveBackVolumeFlow),
            ("3", "Активні видачі", () => OutputRentals(_libraryManager.FetchActiveRentals(), "Активні видачі")),
            ("4", "Усі видачі", () => OutputRentals(_libraryManager.FetchAllRentals(), "Історія всіх видач"))
        });
    }

    private void DisplaySummaryScreen()
    {
        ExecuteScreen("--- СТАТИСТИКА ---", "0. Назад", new (string, string, Action)[]
        {
            ("1", "Топ-5 найпопулярніших книг", OutputTopVolumes),
            ("2", "Читачі з простроченими книгами та штрафами", OutputLateMembers),
            ("3", "Середня тривалість видачі (у днях)", () =>
                Console.WriteLine($"Середня тривалість видачі: {_summaryManager.FetchAverageRentalDurationDayCount():F1} дн.")),
            ("4", "Кількість видач за кожен місяць року", () =>
                OutputMonthlySummary(MyReadInt("Введіть рік (наприклад, 2026): ")))
        });
    }

    private void DisplayFindScreen()
    {
        Console.WriteLine("\n--- ПОШУК КНИГ ---");
        var textVal = MyReadOptionalString("Частина назви або автора (Enter — пропустити): ");
        var yr = MyReadOptionalInt("Рік видання (Enter — пропустити): ");
        var category = MyReadOptionalString("Жанр (Enter — пропустити): ");

        Console.WriteLine("Сортувати за: 1 — назвою, 2 — автором, 3 — роком");
        var orderChoice = MyReadOptionalString("Вибір сортування (за замовчуванням 1): ");
        var orderBy = orderChoice switch
        {
            "2" => "author",
            "3" => "year",
            _ => "title"
        };

        OutputVolumes(_libraryManager.SearchBooks(textVal, yr, category, orderBy));
    }

    private void AppendVolumeFlow()
    {
        var volume = new Book
        {
            Isbn = MyReadRequiredString("ISBN: "),
            Title = MyReadRequiredString("Назва: "),
            Author = MyReadRequiredString("Автор: "),
            Year = MyReadInt("Рік видання: "),
            Genre = MyReadRequiredString("Жанр: "),
            Copies = MyReadInt("Кількість примірників: ")
        };

        _libraryManager.AddBook(volume);
        Console.WriteLine("Книгу успішно додано.");
    }

    private void ChangeVolumeFlow()
    {
        var code = MyReadRequiredString("Введіть ISBN книги для редагування: ");
        var existingVal = _libraryManager.FetchVolumeByCode(code)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{code}' не знайдено.");

        Console.WriteLine($"Редагування: {existingVal.DisplayHeading}");
        _libraryManager.UpdateBook(new Book
        {
            Isbn = existingVal.Isbn,
            Title = MyReadOptionalString($"Нова назва ({existingVal.Title}): ") ?? existingVal.Title,
            Author = MyReadOptionalString($"Новий автор ({existingVal.Author}): ") ?? existingVal.Author,
            Year = MyReadOptionalInt($"Новий рік ({existingVal.Year}): ") ?? existingVal.Year,
            Genre = MyReadOptionalString($"Новий жанр ({existingVal.Genre}): ") ?? existingVal.Genre,
            Copies = MyReadOptionalInt($"Нова кількість примірників ({existingVal.Copies}): ") ?? existingVal.Copies
        });

        Console.WriteLine("Дані книги оновлено.");
    }

    private void DropVolumeFlow()
    {
        var code = MyReadRequiredString("Введіть ISBN книги для видалення: ");
        _libraryManager.RemoveBook(code);
        Console.WriteLine("Книгу видалено.");
    }

    private void AppendMemberFlow()
    {
        _libraryManager.AddReader(new Reader
        {
            CardNumber = MyReadInt("Номер квитка: "),
            FullName = MyReadRequiredString("ПІБ: "),
            Phone = MyReadRequiredString("Телефон: "),
            RegisteredAt = DateTime.Today
        });

        Console.WriteLine("Читача успішно зареєстровано.");
    }

    private void ChangeMemberFlow()
    {
        var ticketNum = MyReadInt("Введіть номер квитка для редагування: ");
        var existingVal = _libraryManager.FetchMemberByTicket(ticketNum)
            ?? throw new InvalidOperationException($"Читача з квитком №{ticketNum} не знайдено.");

        Console.WriteLine($"Редагування: {existingVal.FullName}");
        _libraryManager.UpdateReader(new Reader
        {
            CardNumber = existingVal.CardNumber,
            FullName = MyReadOptionalString($"Нове ПІБ ({existingVal.FullName}): ") ?? existingVal.FullName,
            Phone = MyReadOptionalString($"Новий телефон ({existingVal.Phone}): ") ?? existingVal.Phone,
            RegisteredAt = existingVal.RegisteredAt
        });

        Console.WriteLine("Дані читача оновлено.");
    }

    private void DropMemberFlow()
    {
        var ticketNum = MyReadInt("Введіть номер квитка для видалення: ");
        _libraryManager.RemoveReader(ticketNum);
        Console.WriteLine("Читача видалено.");
    }

    private void LendVolumeFlow()
    {
        var code = MyReadRequiredString("ISBN книги: ");
        var ticketNum = MyReadInt("Номер квитка читача: ");
        var rental = _libraryManager.IssueBook(code, ticketNum, DateTime.Now);
        Console.WriteLine($"Книгу видано (ID видачі: {rental.Id}). Повернути до {rental.DueAt:dd.MM.yyyy}.");
    }

    private void GiveBackVolumeFlow()
    {
        var activeRentals = _libraryManager.FetchActiveRentals();
        if (activeRentals.Count == 0)
        {
            Console.WriteLine("Наразі немає активних видач.");
            return;
        }

        OutputRentals(activeRentals, "Активні видачі");
        var rentalId = MyReadInt("Введіть ID видачі для повернення: ");
        var penalty = _libraryManager.ReturnBook(rentalId, DateTime.Now);

        Console.WriteLine(penalty > 0
            ? $"Книгу повернено із простроченням. Нарахований штраф: {penalty:F2} грн."
            : "Книгу повернено вчасно. Штраф відсутній.");
    }

    private void OutputVolumes(IReadOnlyList<Book> volumes)
    {
        if (volumes.Count == 0)
        {
            Console.WriteLine("Книг не знайдено.");
            return;
        }

        Console.WriteLine();
        foreach (var volume in volumes)
        {
            var availableVal = _libraryManager.FetchAvailableCopies(volume.Isbn);
            Console.WriteLine($"{volume} (Доступно: {availableVal}/{volume.Copies})");
        }
    }

    private void OutputMembers(IReadOnlyList<Reader> members)
    {
        if (members.Count == 0)
        {
            Console.WriteLine("Читачів не знайдено.");
            return;
        }

        Console.WriteLine();
        foreach (var member in members)
        {
            var activeTotal = _libraryManager.FetchActiveMemberRentalsTotal(member.CardNumber);
            Console.WriteLine($"{member} | На руках книг: {activeTotal}/{LibraryManager.MaxRentalsPerMember}");
        }
    }

    private void OutputRentals(IReadOnlyList<Loan> rentals, string headerVal)
    {
        if (rentals.Count == 0)
        {
            Console.WriteLine($"{headerVal}: записів немає.");
            return;
        }

        Console.WriteLine($"\n=== {headerVal} ===");
        foreach (var rental in rentals)
        {
            var volumeHeading = _libraryManager.FetchVolumeByCode(rental.Isbn)?.Title ?? rental.Isbn;
            var memberLabel = _libraryManager.FetchMemberByTicket(rental.CardNumber)?.FullName ?? $"№{rental.CardNumber}";
            var lateDayCount = rental.IsGivenBack ? 0 : rental.FetchLateDayCount(DateTime.Now);
            var lateMark = lateDayCount > 0 ? $" [ПРОСТРОЧЕНО на {lateDayCount} дн.]" : "";
            Console.WriteLine($"{rental} | {volumeHeading} | {memberLabel}{lateMark}");
        }
    }

    private void OutputTopVolumes()
    {
        var topVolumes = _summaryManager.FetchTopPopularVolumes(5);
        if (topVolumes.Count == 0)
        {
            Console.WriteLine("Ще немає історії видач для формування рейтингу.");
            return;
        }

        Console.WriteLine("\nТоп-5 найпопулярніших книг:");
        for (int ix = 0; ix < topVolumes.Count; ix++)
        {
            Console.WriteLine($"{ix + 1}. {topVolumes[ix].Book.DisplayHeading} — видач: {topVolumes[ix].RentalTotal}");
        }
    }

    private void OutputLateMembers()
    {
        var late = _summaryManager.FetchLateMembers(DateTime.Now);
        if (late.Count == 0)
        {
            Console.WriteLine("Прострочених книг наразі немає.");
            return;
        }

        Console.WriteLine("\nЧитачі з простроченими книгами:");
        foreach (var entry in late)
        {
            Console.WriteLine(
                $"Квиток №{entry.Reader.CardNumber} — {entry.Reader.FullName} | Книг: {entry.LateVolumesTotal} | Штраф: {entry.SumPenalty:F2} грн");
        }
    }

    private void OutputMonthlySummary(int yr)
    {
        var summary = _summaryManager.FetchMonthlyRentalCounts(yr);
        Console.WriteLine($"\nКількість видач за {yr} рік:");
        foreach (var statVal in summary)
        {
            Console.WriteLine($"{statVal.MonthLabel,-10}: {statVal.RentalTotal}");
        }
    }

    private static void ExecuteScreen(
        string heading,
        string exitLabelVal,
        (string Key, string MyLabel, Action MyHandler)[] entries,
        bool isMainScreen = false)
    {
        while (true)
        {
            Console.WriteLine($"\n{heading}");
            foreach (var entry in entries)
            {
                Console.WriteLine($"{entry.Key}. {entry.MyLabel}");
            }

            Console.WriteLine(exitLabelVal);
            Console.Write("> ");

            var choiceVal = Console.ReadLine()?.Trim();
            if (choiceVal == "0" || choiceVal is null)
            {
                if (isMainScreen)
                {
                    Console.WriteLine("До побачення!");
                }

                return;
            }

            var selectedVal = entries.FirstOrDefault(ix => ix.Key == choiceVal);
            if (selectedVal.MyHandler is null)
            {
                Console.WriteLine("Некоректний вибір. Спробуйте ще раз.");
                continue;
            }

            try
            {
                selectedVal.MyHandler();
            }
            catch (Exception exx) when (exx is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine($"Помилка: {exx.Message}");
            }
        }
    }

    private static string MyReadRequiredString(string promptVal)
    {
        while (true)
        {
            Console.Write(promptVal);
            var rawVal = Console.ReadLine() ?? throw new InvalidOperationException("Введення перервано.");
            var entered = rawVal.Trim();
            if (!string.IsNullOrWhiteSpace(entered))
            {
                return entered;
            }

            Console.WriteLine("Значення не може бути порожнім. Спробуйте ще раз.");
        }
    }

    private static string? MyReadOptionalString(string promptVal)
    {
        Console.Write(promptVal);
        var entered = Console.ReadLine()?.Trim();
        return string.IsNullOrWhiteSpace(entered) ? null : entered;
    }

    private static int MyReadInt(string promptVal)
    {
        while (true)
        {
            Console.Write(promptVal);
            var rawVal = Console.ReadLine() ?? throw new InvalidOperationException("Введення перервано.");
            if (int.TryParse(rawVal.Trim(), out var val))
            {
                return val;
            }

            Console.WriteLine("Некоректне ціле число. Спробуйте ще раз.");
        }
    }

    private static int? MyReadOptionalInt(string promptVal)
    {
        while (true)
        {
            Console.Write(promptVal);
            var rawVal = Console.ReadLine();
            if (rawVal is null)
            {
                return null;
            }

            var entered = rawVal.Trim();
            if (string.IsNullOrWhiteSpace(entered))
            {
                return null;
            }

            if (int.TryParse(entered, out var val))
            {
                return val;
            }

            Console.WriteLine("Некоректне число. Введіть ціле число або натисніть Enter для пропуску.");
        }
    }
}
