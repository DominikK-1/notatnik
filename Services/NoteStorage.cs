using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using notatnik.Models;

namespace notatnik.Services;

public sealed record NoteLoadResult(IReadOnlyList<Note> Notes, string? ErrorMessage);

public interface INoteStorage
{
    string FilePath { get; }
    NoteLoadResult LoadNotes();
    void SaveNotes(IEnumerable<Note> notes);
}

public sealed class NoteStorage : INoteStorage
{
    private const string AppDirectoryName = "Notatnik";
    private const string NotesFileName = "notes.json";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        FilePath = filePath ?? GetDefaultFilePath();
    }

    public static string GetDefaultFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, AppDirectoryName, NotesFileName);
    }

    public NoteLoadResult LoadNotes()
    {
        if (!File.Exists(FilePath))
        {
            return new NoteLoadResult([], null);
        }

        try
        {
            var json = File.ReadAllText(FilePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new NoteLoadResult([], null);
            }

            var notes = JsonSerializer.Deserialize<List<Note>>(json, JsonOptions);
            if (notes is null)
            {
                return new NoteLoadResult([], "Plik z notatkami ma nieprawidłową strukturę JSON.");
            }

            var validNotes = notes
                .Where(n => n is not null)
                .OrderByDescending(n => n.UpdatedAt)
                .ToList();

            return new NoteLoadResult(validNotes, null);
        }
        catch (JsonException)
        {
            return new NoteLoadResult([], "Plik z notatkami jest uszkodzony (niepoprawny format JSON). Rozpoczęto z pustą listą.");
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
        if (string.IsNullOrEmpty(directory))
        {
            directory = Directory.GetCurrentDirectory();
        }

        Directory.CreateDirectory(directory);

        var ordered = notes
            .OrderByDescending(n => n.UpdatedAt)
            .ToList();

        var json = JsonSerializer.Serialize(ordered, JsonOptions);
        var tempPath = Path.Combine(directory, $"{Path.GetFileName(FilePath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, Utf8NoBom))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            File.Move(tempPath, FilePath, overwrite: true);
        }
        catch
        {
            TryDeleteTempFile(tempPath);
            throw;
        }
    }

    private static void TryDeleteTempFile(string tempPath)
    {
        try
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
        catch
        {
            // Ignorujemy błąd sprzątania pliku tymczasowego, aby nie zasłonić właściwego wyjątku.
        }
    }
}
