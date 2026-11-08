using System.Text;
using Library.Services;
using Library.Storage;
using Library.UI;

namespace Library;

public static class Program
{
    private const string InfoFileLabel = "library_data.json";

    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        try
        {
            IRepository store = new JsonStore(InfoFileLabel);
            var libraryManager = new LibraryManager(store);

            // Якщо це перший запуск і файл даних порожній, додаємо вигадані приклади
            libraryManager.SeedSampleInfoIfEmpty();

            var summaryManager = new SummaryManager(libraryManager);
            var uix = new MyLibraryConsoleUI(libraryManager, summaryManager);
            uix.Execute();
        }
        catch (Exception exx)
        {
            Console.WriteLine($"Критична помилка запуску: {exx.Message}");
        }
    }
}
