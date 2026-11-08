using Library.Models;

namespace Library.Services;

/// <summary>
/// Основний інтерфейс сервісу керування бібліотекою.
/// </summary>
public interface ILibraryService
{
    void AddBook(Book volume);
    void UpdateBook(Book volume);
    void RemoveBook(string code);

    void AddReader(Reader member);
    void UpdateReader(Reader member);
    void RemoveReader(int ticketNum);

    Loan IssueBook(string code, int ticketNum, DateTime nowVal);
    decimal ReturnBook(int rentalId, DateTime nowVal);

    IReadOnlyList<Book> SearchBooks(string? textVal, int? yr, string? category, string orderBy);

    // Додаткові методи для перегляду даних та підрахунків
    IReadOnlyList<Book> FetchAllVolumes();
    Book? FetchVolumeByCode(string code);
    IReadOnlyList<Reader> FetchAllMembers();
    Reader? FetchMemberByTicket(int ticketNum);
    IReadOnlyList<Loan> FetchAllRentals();
    IReadOnlyList<Loan> FetchActiveRentals();
    int FetchAvailableCopies(string code);
    int FetchActiveMemberRentalsTotal(int ticketNum);
}
