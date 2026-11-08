using Library.Models;
using Library.Storage;

namespace Library.Services;

/// <summary>
/// Реалізація бізнес-логіки бібліотеки: книги, читачі, видачі, повернення та пошук.
/// </summary>
public class LibraryManager : ILibraryService
{
    public const int MaxRentalsPerMember = 3;
    public const int RentalDurationDayCount = 14;
    public const decimal DailyPenaltyUah = 5m;

    private readonly IRepository _store;
    private readonly LibraryData _info;

    public LibraryManager(IRepository store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _info = _store.Load();
    }

    public void AddBook(Book volume)
    {
        VerifyVolume(volume);

        var normalizedCode = volume.Isbn.Trim();
        if (_info.Books.Any(bx => bx.Isbn.Equals(normalizedCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Книга з ISBN '{normalizedCode}' вже існує у фонді.");
        }

        _info.Books.Add(new Book
        {
            Isbn = normalizedCode,
            Title = volume.Title.Trim(),
            Author = volume.Author.Trim(),
            Year = volume.Year,
            Genre = volume.Genre.Trim(),
            Copies = volume.Copies
        });

        _store.Save(_info);
    }

    public void UpdateBook(Book volume)
    {
        VerifyVolume(volume);

        var existingVal = LookupVolumeOrThrow(volume.Isbn);
        var activeLent = TotalActiveRentalsForVolume(existingVal.Isbn);

        if (volume.Copies < activeLent)
        {
            throw new InvalidOperationException(
                $"Не можна встановити кількість примірників ({volume.Copies}) меншу, ніж зараз видано читачам ({activeLent}).");
        }

        existingVal.Title = volume.Title.Trim();
        existingVal.Author = volume.Author.Trim();
        existingVal.Year = volume.Year;
        existingVal.Genre = volume.Genre.Trim();
        existingVal.Copies = volume.Copies;

        _store.Save(_info);
    }

    public void RemoveBook(string code)
    {
        var existingVal = LookupVolumeOrThrow(code);
        var activeLent = TotalActiveRentalsForVolume(existingVal.Isbn);

        if (activeLent > 0)
        {
            throw new InvalidOperationException(
                $"Не можна видалити книгу '{existingVal.Title}', бо {activeLent} примірник(ів) ще не повернуто.");
        }

        _info.Books.Remove(existingVal);
        _store.Save(_info);
    }

    public void AddReader(Reader member)
    {
        VerifyMember(member);

        if (_info.Readers.Any(rx => rx.CardNumber == member.CardNumber))
        {
            throw new InvalidOperationException($"Читач із номером квитка {member.CardNumber} вже зареєстрований.");
        }

        _info.Readers.Add(new Reader
        {
            CardNumber = member.CardNumber,
            FullName = member.FullName.Trim(),
            Phone = member.Phone.Trim(),
            RegisteredAt = member.RegisteredAt == default ? DateTime.Today : member.RegisteredAt
        });

        _store.Save(_info);
    }

    public void UpdateReader(Reader member)
    {
        VerifyMember(member);

        var existingVal = LookupMemberOrThrow(member.CardNumber);
        existingVal.FullName = member.FullName.Trim();
        existingVal.Phone = member.Phone.Trim();
        if (member.RegisteredAt != default)
        {
            existingVal.RegisteredAt = member.RegisteredAt;
        }

        _store.Save(_info);
    }

    public void RemoveReader(int ticketNum)
    {
        var existingVal = LookupMemberOrThrow(ticketNum);
        var activeRentals = FetchActiveMemberRentalsTotal(ticketNum);

        if (activeRentals > 0)
        {
            throw new InvalidOperationException(
                $"Не можна видалити читача '{existingVal.FullName}', бо він має {activeRentals} невернуту(их) книгу(и).");
        }

        _info.Readers.Remove(existingVal);
        _store.Save(_info);
    }

    public Loan IssueBook(string code, int ticketNum, DateTime nowVal)
    {
        var volume = LookupVolumeOrThrow(code);
        var member = LookupMemberOrThrow(ticketNum);

        var memberRentalsTotal = FetchActiveMemberRentalsTotal(member.CardNumber);
        if (memberRentalsTotal >= MaxRentalsPerMember)
        {
            throw new InvalidOperationException(
                $"Читач '{member.FullName}' вже має максимальну кількість книг ({MaxRentalsPerMember}).");
        }

        var availableVal = FetchAvailableCopies(volume.Isbn);
        if (availableVal <= 0)
        {
            throw new InvalidOperationException($"Немає вільних примірників книги '{volume.Title}'.");
        }

        var nextIdVal = _info.Loans.Count == 0 ? 1 : _info.Loans.Max(lx => lx.Id) + 1;
        var rental = new Loan
        {
            Id = nextIdVal,
            Isbn = volume.Isbn,
            CardNumber = member.CardNumber,
            IssuedAt = nowVal,
            DueAt = nowVal.AddDays(RentalDurationDayCount),
            ReturnedAt = null
        };

        _info.Loans.Add(rental);
        _store.Save(_info);
        return rental;
    }

    public decimal ReturnBook(int rentalId, DateTime nowVal)
    {
        var rental = _info.Loans.FirstOrDefault(lx => lx.Id == rentalId)
            ?? throw new InvalidOperationException($"Видачу з ID {rentalId} не знайдено.");

        if (rental.IsGivenBack)
        {
            throw new InvalidOperationException($"Книга за видачею #{rentalId} вже була повернена {rental.ReturnedAt:dd.MM.yyyy}.");
        }

        rental.ReturnedAt = nowVal;
        var lateDayCount = rental.FetchLateDayCount(nowVal);
        var penalty = lateDayCount * DailyPenaltyUah;

        _store.Save(_info);
        return penalty;
    }

    public IReadOnlyList<Book> SearchBooks(string? textVal, int? yr, string? category, string orderBy)
    {
        IEnumerable<Book> queryVal = _info.Books;

        if (!string.IsNullOrWhiteSpace(textVal))
        {
            var termVal = textVal.Trim();
            queryVal = queryVal.Where(bx =>
                bx.Title.Contains(termVal, StringComparison.OrdinalIgnoreCase) ||
                bx.Author.Contains(termVal, StringComparison.OrdinalIgnoreCase));
        }

        if (yr.HasValue)
        {
            queryVal = queryVal.Where(bx => bx.Year == yr.Value);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var gx = category.Trim();
            queryVal = queryVal.Where(bx => bx.Genre.Contains(gx, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = (orderBy ?? "").Trim().ToLowerInvariant() switch
        {
            "author" or "автор" => queryVal.OrderBy(bx => bx.Author, StringComparer.CurrentCultureIgnoreCase)
                                        .ThenBy(bx => bx.Title, StringComparer.CurrentCultureIgnoreCase),
            "year" or "рік" => queryVal.OrderBy(bx => bx.Year)
                                   .ThenBy(bx => bx.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => queryVal.OrderBy(bx => bx.Title, StringComparer.CurrentCultureIgnoreCase)
        };

        return ordered.ToList();
    }

    public IReadOnlyList<Book> FetchAllVolumes()
    {
        return _info.Books
            .OrderBy(bx => bx.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public Book? FetchVolumeByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalizedVal = code.Trim();
        return _info.Books.FirstOrDefault(bx => bx.Isbn.Equals(normalizedVal, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Reader> FetchAllMembers()
    {
        return _info.Readers
            .OrderBy(rx => rx.CardNumber)
            .ToList();
    }

    public Reader? FetchMemberByTicket(int ticketNum)
    {
        return _info.Readers.FirstOrDefault(rx => rx.CardNumber == ticketNum);
    }

    public IReadOnlyList<Loan> FetchAllRentals()
    {
        return _info.Loans.OrderByDescending(lx => lx.IssuedAt).ToList();
    }

    public IReadOnlyList<Loan> FetchActiveRentals()
    {
        return _info.Loans
            .Where(lx => !lx.IsGivenBack)
            .OrderBy(lx => lx.DueAt)
            .ToList();
    }

    public int FetchAvailableCopies(string code)
    {
        var volume = FetchVolumeByCode(code);
        if (volume == null)
        {
            return 0;
        }

        return Math.Max(0, volume.Copies - TotalActiveRentalsForVolume(volume.Isbn));
    }

    public int FetchActiveMemberRentalsTotal(int ticketNum)
    {
        return _info.Loans.Count(lx => lx.CardNumber == ticketNum && !lx.IsGivenBack);
    }

    /// <summary>
    /// Заповнює порожню бібліотеку вигаданими тестовими даними для демонстрації роботи.
    /// </summary>
    public void SeedSampleInfoIfEmpty()
    {
        if (_info.Books.Count > 0 || _info.Readers.Count > 0 || _info.Loans.Count > 0)
        {
            return;
        }

        _info.Books.AddRange(new[]
        {
            new Book { Isbn = "978-0-00-000101-1", Title = "Тіні старого маяка", Author = "Савчук Андрій", Year = 2019, Genre = "Детектив", Copies = 4 },
            new Book { Isbn = "978-0-00-000102-8", Title = "Алгоритми на практиці", Author = "Лисенко Марія", Year = 2022, Genre = "Навчальна", Copies = 3 },
            new Book { Isbn = "978-0-00-000103-5", Title = "Зоряний маршрут", Author = "Гнатюк Олег", Year = 2020, Genre = "Фантастика", Copies = 2 },
            new Book { Isbn = "978-0-00-000104-2", Title = "Основи баз даних", Author = "Лисенко Марія", Year = 2021, Genre = "Навчальна", Copies = 5 },
            new Book { Isbn = "978-0-00-000105-9", Title = "Листи з карпатської осені", Author = "Романенко Ірина", Year = 2018, Genre = "Роман", Copies = 3 },
            new Book { Isbn = "978-0-00-000106-6", Title = "Чистий код у C#", Author = "Демченко Павло", Year = 2024, Genre = "Навчальна", Copies = 2 }
        });

        var baseMoment = DateTime.Today;
        _info.Readers.AddRange(new[]
        {
            new Reader { CardNumber = 1001, FullName = "Коваленко Тарас Ігорович", Phone = "+380001112233", RegisteredAt = baseMoment.AddMonths(-8) },
            new Reader { CardNumber = 1002, FullName = "Мельник Олена Василівна", Phone = "+380002223344", RegisteredAt = baseMoment.AddMonths(-5) },
            new Reader { CardNumber = 1003, FullName = "Бондаренко Максим Петрович", Phone = "+380003334455", RegisteredAt = baseMoment.AddMonths(-2) },
            new Reader { CardNumber = 1004, FullName = "Ткаченко Дарина Сергіївна", Phone = "+380004445566", RegisteredAt = baseMoment.AddMonths(-1) }
        });

        // Кілька завершених і активних видач (у тому числі прострочена для перевірки статистики)
        _info.Loans.AddRange(new[]
        {
            new Loan { Id = 1, Isbn = "978-0-00-000102-8", CardNumber = 1001, IssuedAt = baseMoment.AddDays(-45), DueAt = baseMoment.AddDays(-31), ReturnedAt = baseMoment.AddDays(-35) },
            new Loan { Id = 2, Isbn = "978-0-00-000101-1", CardNumber = 1002, IssuedAt = baseMoment.AddDays(-30), DueAt = baseMoment.AddDays(-16), ReturnedAt = baseMoment.AddDays(-18) },
            new Loan { Id = 3, Isbn = "978-0-00-000102-8", CardNumber = 1003, IssuedAt = baseMoment.AddDays(-25), DueAt = baseMoment.AddDays(-11), ReturnedAt = baseMoment.AddDays(-10) },
            new Loan { Id = 4, Isbn = "978-0-00-000103-5", CardNumber = 1001, IssuedAt = baseMoment.AddDays(-20), DueAt = baseMoment.AddDays(-6), ReturnedAt = null },
            new Loan { Id = 5, Isbn = "978-0-00-000106-6", CardNumber = 1004, IssuedAt = baseMoment.AddDays(-4), DueAt = baseMoment.AddDays(10), ReturnedAt = null }
        });

        _store.Save(_info);
    }

    private int TotalActiveRentalsForVolume(string code)
    {
        return _info.Loans.Count(lx => lx.Isbn.Equals(code, StringComparison.OrdinalIgnoreCase) && !lx.IsGivenBack);
    }

    private Book LookupVolumeOrThrow(string code)
    {
        return FetchVolumeByCode(code)
            ?? throw new InvalidOperationException($"Книгу з ISBN '{code}' не знайдено.");
    }

    private Reader LookupMemberOrThrow(int ticketNum)
    {
        return FetchMemberByTicket(ticketNum)
            ?? throw new InvalidOperationException($"Читача з номером квитка {ticketNum} не знайдено.");
    }

    private static void VerifyVolume(Book volume)
    {
        ArgumentNullException.ThrowIfNull(volume);

        if (string.IsNullOrWhiteSpace(volume.Isbn))
        {
            throw new ArgumentException("ISBN книги не може бути порожнім.");
        }

        if (string.IsNullOrWhiteSpace(volume.Title))
        {
            throw new ArgumentException("Назва книги не може бути порожньою.");
        }

        if (string.IsNullOrWhiteSpace(volume.Author))
        {
            throw new ArgumentException("Автор книги не може бути порожнім.");
        }

        if (string.IsNullOrWhiteSpace(volume.Genre))
        {
            throw new ArgumentException("Жанр книги не може бути порожнім.");
        }

        var maxYr = DateTime.Now.Year + 1;
        if (volume.Year < 1450 || volume.Year > maxYr)
        {
            throw new ArgumentException($"Рік видання має бути в межах від 1450 до {maxYr}.");
        }

        if (volume.Copies < 1)
        {
            throw new ArgumentException("Кількість примірників має бути не менше 1.");
        }
    }

    private static void VerifyMember(Reader member)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (member.CardNumber <= 0)
        {
            throw new ArgumentException("Номер читацького квитка має бути додатним числом.");
        }

        if (string.IsNullOrWhiteSpace(member.FullName))
        {
            throw new ArgumentException("ПІБ читача не може бути порожнім.");
        }

        if (string.IsNullOrWhiteSpace(member.Phone))
        {
            throw new ArgumentException("Телефон читача не може бути порожнім.");
        }
    }
}
