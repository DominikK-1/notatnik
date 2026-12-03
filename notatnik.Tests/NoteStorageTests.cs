using System;
using System.IO;
using System.Linq;
using notatnik.Models;
using notatnik.Services;

namespace notatnik.Tests;

public sealed class NoteStorageTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _notesFilePath;

    public NoteStorageTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"notatnik-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
        _notesFilePath = Path.Combine(_tempDirectory, "notes.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void GetDefaultFilePath_PointsToApplicationDataNotatnikNotesJson()
    {
        var defaultPath = NoteStorage.GetDefaultFilePath();
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        Assert.StartsWith(appData, defaultPath);
        Assert.Equal("notes.json", Path.GetFileName(defaultPath));
    }

    [Fact]
    public void LoadNotes_WhenFileDoesNotExist_ReturnsEmptyWithoutError()
    {
        var storage = new NoteStorage(_notesFilePath);

        var result = storage.LoadNotes();

        Assert.Empty(result.Notes);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void LoadNotes_WhenFileIsCorrupted_ReturnsEmptyWithErrorMessage()
    {
        File.WriteAllText(_notesFilePath, "{ invalid json [");
        var storage = new NoteStorage(_notesFilePath);

        var result = storage.LoadNotes();

        Assert.Empty(result.Notes);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public void SaveNotesAndLoadNotes_RoundTripsAndSortsNewestFirst()
    {
        var storage = new NoteStorage(_notesFilePath);
        var older = new Note
        {
            Id = Guid.NewGuid(),
            Title = "Starsza",
            Content = "Treść starszej",
            UpdatedAt = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero)
        };
        var newer = new Note
        {
            Id = Guid.NewGuid(),
            Title = "Nowsza",
            Content = "Linia 1\nLinia 2",
            UpdatedAt = new DateTimeOffset(2026, 1, 15, 18, 30, 0, TimeSpan.FromHours(1))
        };

        storage.SaveNotes([older, newer]);
        var result = storage.LoadNotes();

        Assert.Null(result.ErrorMessage);
        Assert.Equal(2, result.Notes.Count);
        Assert.Equal(newer.Id, result.Notes[0].Id);
        Assert.Equal("Nowsza", result.Notes[0].Title);
        Assert.Equal("Linia 1\nLinia 2", result.Notes[0].Content);
        Assert.Equal(newer.UpdatedAt, result.Notes[0].UpdatedAt);
        Assert.Equal(older.Id, result.Notes[1].Id);

        var tempFiles = Directory.GetFiles(_tempDirectory, "*.tmp");
        Assert.Empty(tempFiles);
    }

    [Fact]
    public void SaveNotes_OverwritesExistingFileSafely()
    {
        var storage = new NoteStorage(_notesFilePath);
        storage.SaveNotes([
            new Note { Title = "Pierwsza", Content = "A", UpdatedAt = DateTimeOffset.UtcNow }
        ]);

        storage.SaveNotes([
            new Note { Title = "Druga", Content = "B", UpdatedAt = DateTimeOffset.UtcNow }
        ]);

        var result = storage.LoadNotes();

        Assert.Null(result.ErrorMessage);
        var single = Assert.Single(result.Notes);
        Assert.Equal("Druga", single.Title);
        Assert.Equal("B", single.Content);
    }
}
