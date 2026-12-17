using System;
using System.Globalization;

namespace notatnik;

public sealed record NoteEntry(DateTime CreatedAt, string Title, string Content)
{
    public string FormattedDate =>
        CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
