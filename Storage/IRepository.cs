using Library.Models;

namespace Library.Storage;

public interface IRepository
{
    LibraryData Load();
    void Save(LibraryData info2);
}

public class LibraryData
{
    public List<Book> Books { get; set; } = new();
    public List<Reader> Readers { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
}
