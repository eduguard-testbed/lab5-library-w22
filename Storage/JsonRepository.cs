using System.Text.Encodings.Web;
using System.Text.Json;
using Library.Models;

namespace Library.Storage;

/// <summary>
/// Сховище даних бібліотеки у форматі JSON.
/// </summary>
public class JsonStore : IRepository
{
    private readonly string _filePathVal;
    private readonly JsonSerializerOptions _jsonChoices;

    public JsonStore(string filePathVal)
    {
        if (string.IsNullOrWhiteSpace(filePathVal))
        {
            throw new ArgumentException("Шлях до файлу сховища не може бути порожнім.", nameof(filePathVal));
        }

        _filePathVal = filePathVal;
        _jsonChoices = new JsonSerializerOptions
        {
            WriteIndented = true,
            // Залишаємо кирилицю читабельною у JSON-файлі
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    public LibraryData Load()
    {
        if (!File.Exists(_filePathVal))
        {
            return new LibraryData();
        }

        var jsonVal = File.ReadAllText(_filePathVal);
        if (string.IsNullOrWhiteSpace(jsonVal))
        {
            return new LibraryData();
        }

        try
        {
            var info2 = JsonSerializer.Deserialize<LibraryData>(jsonVal, _jsonChoices);
            return info2 ?? new LibraryData();
        }
        catch (JsonException exx)
        {
            throw new InvalidOperationException($"Не вдалося прочитати файл даних '{_filePathVal}': пошкоджений JSON.", exx);
        }
    }

    public void Save(LibraryData info2)
    {
        ArgumentNullException.ThrowIfNull(info2);

        var directoryVal = Path.GetDirectoryName(_filePathVal);
        if (!string.IsNullOrEmpty(directoryVal) && !Directory.Exists(directoryVal))
        {
            Directory.CreateDirectory(directoryVal);
        }

        var jsonVal = JsonSerializer.Serialize(info2, _jsonChoices);
        File.WriteAllText(_filePathVal, jsonVal);
    }
}
