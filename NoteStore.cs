using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace notatnik;

public sealed class NoteStore
{
    private const string TimestampFormat = "yyyy-MM-dd HH:mm";
    private static readonly UTF8Encoding Utf8WithoutBom = new(false, true);

    private readonly string _filePath;

    public NoteStore(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
    }

    public static string CreateDefaultPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "notatnik.csproj")))
            {
                return Path.Combine(directory.FullName, "notatki.md");
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Nie znaleziono katalogu projektu zawierającego notatnik.csproj.");
    }

    public IReadOnlyList<NoteEntry> Load()
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<NoteEntry>();
        }

        var text = File.ReadAllText(_filePath, Utf8WithoutBom);
        if (text.Length == 0)
        {
            return Array.Empty<NoteEntry>();
        }

        var notes = new List<NoteEntry>();
        var bodyLines = new List<string>();
        DateTime createdAt = default;
        string? title = null;

        foreach (var line in NormalizeLineEndings(text).Split('\n'))
        {
            if (TryParseHeader(line, out var parsedCreatedAt, out var parsedTitle))
            {
                if (title is not null && bodyLines.Count > 0 && bodyLines[^1].Length == 0)
                {
                    bodyLines.RemoveAt(bodyLines.Count - 1);
                }

                AddCurrentNote(notes, createdAt, title, bodyLines);
                createdAt = parsedCreatedAt;
                title = parsedTitle;
                bodyLines.Clear();
            }
            else if (title is null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    throw new InvalidDataException("Plik notatek ma nieprawidłowy format.");
                }
            }
            else
            {
                bodyLines.Add(line);
            }
        }

        AddCurrentNote(notes, createdAt, title, bodyLines);
        if (!string.IsNullOrWhiteSpace(text) && notes.Count == 0)
        {
            throw new InvalidDataException(
                "Plik notatek nie zawiera wpisów w obsługiwanym formacie.");
        }

        return notes.OrderByDescending(note => note.CreatedAt).ToArray();
    }

    public void Save(IEnumerable<NoteEntry> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);

        var serializedNotes = notes
            .OrderByDescending(note => note.CreatedAt)
            .Select(Serialize);
        var content = string.Join("\n\n", serializedNotes);
        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("Nie można ustalić katalogu pliku notatek.");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(_filePath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(temporaryPath, content, Utf8WithoutBom);
            File.Move(temporaryPath, _filePath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static string Serialize(NoteEntry note)
    {
        if (string.IsNullOrWhiteSpace(note.Title) ||
            note.Title.Contains('\n') ||
            note.Title.Contains('\r'))
        {
            throw new ArgumentException("Tytuł notatki musi być niepusty i jednowierszowy.");
        }

        return $"## {note.CreatedAt.ToString(TimestampFormat, CultureInfo.InvariantCulture)} — {note.Title}\n" +
            NormalizeLineEndings(note.Content);
    }

    private static void AddCurrentNote(
        ICollection<NoteEntry> notes,
        DateTime createdAt,
        string? title,
        IReadOnlyCollection<string> bodyLines)
    {
        if (title is not null)
        {
            notes.Add(new NoteEntry(createdAt, title, string.Join('\n', bodyLines)));
        }
    }

    private static bool TryParseHeader(string line, out DateTime createdAt, out string title)
    {
        createdAt = default;
        title = string.Empty;

        if (!line.StartsWith("## ", StringComparison.Ordinal))
        {
            return false;
        }

        var separatorIndex = line.IndexOf(" — ", 3, StringComparison.Ordinal);
        if (separatorIndex < 0 ||
            !DateTime.TryParseExact(
                line.Substring(3, separatorIndex - 3),
                TimestampFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out createdAt))
        {
            return false;
        }

        title = line.Substring(separatorIndex + 3);
        return true;
    }

    private static string NormalizeLineEndings(string value)
    {
        return value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }
}
