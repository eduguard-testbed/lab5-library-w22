using System.Text.Json.Serialization;

namespace Library.Models;

/// <summary>
/// Модель книги у бібліотечному фонді.
/// </summary>
public class Book
{
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int Year { get; set; }
    public string Genre { get; set; } = "";
    public int Copies { get; set; }

    // Короткий опис книги для виведення у списках
    [JsonIgnore]
    public string DisplayHeading => $"{Title} — {Author} ({Year})";

    public override string ToString()
    {
        return $"[{Isbn}] {Title} | {Author} | {Year} | {Genre} | Примірників: {Copies}";
    }
}
