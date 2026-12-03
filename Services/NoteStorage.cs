using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using notatnik.Models;

namespace notatnik.Services;

public partial class NoteStorage
{
    private const string DateFormat = "yyyy-MM-dd HH:mm";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    [GeneratedRegex(@"^## (\d{4}-\d{2}-\d{2} \d{2}:\d{2})\s+[—–-]\s*(.*)$")]
    private static partial Regex HeaderRegex();

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(ResolveProjectDirectory(), "notatki.md");
    }

    public List<Note> LoadNotes()
    {
        if (!File.Exists(FilePath))
        {
            return [];
        }

        var text = File.ReadAllText(FilePath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var notes = new List<Note>();

        DateTime? currentDate = null;
        string? currentTitle = null;
        var bodyLines = new List<string>();

        void FlushCurrent()
        {
            if (currentTitle is null || currentDate is null)
            {
                return;
            }

            // Usuń pojedynczą pustą linię po nagłówku oraz puste linie oddzielające kolejny wpis
            var start = 0;
            if (bodyLines.Count > 0 && string.IsNullOrEmpty(bodyLines[0]))
            {
                start = 1;
            }

            var end = bodyLines.Count - 1;
            while (end >= start && string.IsNullOrEmpty(bodyLines[end]))
            {
                end--;
            }

            var content = start <= end
                ? string.Join(Environment.NewLine, bodyLines.GetRange(start, end - start + 1))
                : string.Empty;

            notes.Add(new Note
            {
                Title = currentTitle,
                Content = content,
                UpdatedAt = currentDate.Value
            });
        }

        foreach (var line in lines)
        {
            var match = HeaderRegex().Match(line);
            if (match.Success &&
                DateTime.TryParseExact(
                    match.Groups[1].Value,
                    DateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate))
            {
                FlushCurrent();
                currentDate = parsedDate;
                currentTitle = match.Groups[2].Value.Trim();
                bodyLines.Clear();
            }
            else if (currentTitle is not null)
            {
                bodyLines.Add(line);
            }
        }

        FlushCurrent();
        return notes;
    }

    public void SaveNotes(IEnumerable<Note> notes)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var ordered = notes
            .OrderByDescending(n => n.UpdatedAt)
            .ToList();

        var sb = new StringBuilder();
        for (var i = 0; i < ordered.Count; i++)
        {
            var note = ordered[i];
            var singleLineTitle = note.Title
                .Replace("\r\n", " ")
                .Replace('\n', ' ')
                .Replace('\r', ' ')
                .Trim();

            var normalizedContent = note.Content
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .TrimEnd('\n');

            sb.Append("## ")
              .Append(note.UpdatedAt.ToString(DateFormat, CultureInfo.InvariantCulture))
              .Append(" — ")
              .Append(singleLineTitle)
              .Append('\n');

            if (!string.IsNullOrEmpty(normalizedContent))
            {
                sb.Append('\n')
                  .Append(normalizedContent)
                  .Append('\n');
            }

            if (i < ordered.Count - 1)
            {
                sb.Append('\n');
            }
        }

        File.WriteAllText(FilePath, sb.ToString(), Utf8NoBom);
    }

    private static string ResolveProjectDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (dir.GetFiles("*.csproj").Length > 0)
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
