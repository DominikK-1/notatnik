using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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
        _notesFilePath = Path.Combine(_tempDirectory, "notatki.md");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void GetDefaultFilePath_PointsToNotatkiMd()
    {
        var defaultPath = NoteStorage.GetDefaultFilePath();

        Assert.Equal("notatki.md", Path.GetFileName(defaultPath));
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
    public void SaveNotesAndLoadNotes_UsesMarkdownFormatWithPolishCharactersAndNewestFirst()
    {
        var storage = new NoteStorage(_notesFilePath);
        var older = new Note
        {
            Title = "Zakupy",
            Content = "mleko\nchleb",
            UpdatedAt = new DateTimeOffset(2026, 9, 7, 9, 15, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 9, 7, 9, 15, 0)))
        };
        var newer = new Note
        {
            Title = "Zażółć gęślą jaźń - plan",
            Content = "Pierwsza linia\nDruga linia z ąęćłńóśźż",
            UpdatedAt = new DateTimeOffset(2026, 9, 8, 14, 32, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 9, 8, 14, 32, 0)))
        };

        storage.SaveNotes([older, newer]);

        var rawMarkdown = File.ReadAllText(_notesFilePath, Encoding.UTF8);
        var expected =
            "## 2026-09-08 14:32 — Zażółć gęślą jaźń - plan\n" +
            "\n" +
            "Pierwsza linia\n" +
            "Druga linia z ąęćłńóśźż\n" +
            "\n" +
            "## 2026-09-07 09:15 — Zakupy\n" +
            "\n" +
            "mleko\n" +
            "chleb\n";

        Assert.Equal(expected, rawMarkdown);
        Assert.DoesNotContain("\\u", rawMarkdown);

        var result = storage.LoadNotes();
        Assert.Null(result.ErrorMessage);
        Assert.Equal(2, result.Notes.Count);
        Assert.Equal("Zażółć gęślą jaźń - plan", result.Notes[0].Title);
        Assert.Equal($"Pierwsza linia{Environment.NewLine}Druga linia z ąęćłńóśźż", result.Notes[0].Content);
        Assert.Equal("Zakupy", result.Notes[1].Title);
        Assert.Equal($"mleko{Environment.NewLine}chleb", result.Notes[1].Content);
    }

    [Fact]
    public void SaveNotes_AfterFiveAdditions_KeepsAllFiveNotesWithNewestFirst()
    {
        var storage = new NoteStorage(_notesFilePath);
        var baseTime = new DateTime(2026, 12, 3, 10, 0, 0);
        var offset = TimeZoneInfo.Local.GetUtcOffset(baseTime);
        var notes = new List<Note>();

        for (var i = 1; i <= 5; i++)
        {
            notes.Insert(0, new Note
            {
                Title = $"Notatka nr {i} - ąęóś",
                Content = $"Treść notatki {i}",
                UpdatedAt = new DateTimeOffset(baseTime.AddMinutes(i), offset)
            });

            storage.SaveNotes(notes);
        }

        var result = storage.LoadNotes();

        Assert.Null(result.ErrorMessage);
        Assert.Equal(5, result.Notes.Count);
        Assert.Equal("Notatka nr 5 - ąęóś", result.Notes[0].Title);
        Assert.Equal("Notatka nr 4 - ąęóś", result.Notes[1].Title);
        Assert.Equal("Notatka nr 3 - ąęóś", result.Notes[2].Title);
        Assert.Equal("Notatka nr 2 - ąęóś", result.Notes[3].Title);
        Assert.Equal("Notatka nr 1 - ąęóś", result.Notes[4].Title);
    }
}
