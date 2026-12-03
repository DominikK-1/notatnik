using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using notatnik.Models;

namespace notatnik.Services;

public sealed record NoteLoadResult(IReadOnlyList<Note> Notes, string? ErrorMessage);

public interface INoteStorage
{
    string FilePath { get; }
    NoteLoadResult LoadNotes();
    void SaveNotes(IEnumerable<Note> notes);
}

public sealed partial class NoteStorage : INoteStorage
{
    private const string NotesFileName = "notatki.md";
    private const string DateFormat = "yyyy-MM-dd HH:mm";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    [GeneratedRegex(@"^## (\d{4}-\d{2}-\d{2} \d{2}:\d{2})\s+[—–-]\s*(.*)$")]
    private static partial Regex HeaderRegex();

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        FilePath = filePath ?? GetDefaultFilePath();
    }

    public static string GetDefaultFilePath()
    {
        return Path.Combine(ResolveProjectDirectory(), NotesFileName);
    }

    public NoteLoadResult LoadNotes()
    {
        if (!File.Exists(FilePath))
        {
            return new NoteLoadResult([], null);
        }

        try
        {
            var text = File.ReadAllText(FilePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(text))
            {
                return new NoteLoadResult([], null);
            }

            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var notes = new List<Note>();

            DateTimeOffset? currentDate = null;
            string? currentTitle = null;
            var bodyLines = new List<string>();

            void FlushCurrent()
            {
                if (currentTitle is null || currentDate is null)
                {
                    return;
                }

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
                    DateTimeOffset.TryParseExact(
                        match.Groups[1].Value,
                        DateFormat,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeLocal,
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
            return new NoteLoadResult(notes, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new NoteLoadResult([], $"Nie można odczytać pliku z notatkami: {ex.Message}");
        }
    }

    public void SaveNotes(IEnumerable<Note> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);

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
              .Append(note.UpdatedAt.ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture))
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
