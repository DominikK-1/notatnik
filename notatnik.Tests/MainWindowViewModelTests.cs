using System;
using System.IO;
using notatnik.Models;
using notatnik.Services;
using notatnik.ViewModels;

namespace notatnik.Tests;

public sealed class MainWindowViewModelTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly NoteStorage _storage;

    public MainWindowViewModelTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"notatnik-vm-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
        _storage = new NoteStorage(Path.Combine(_tempDirectory, "notatki.md"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            foreach (var file in Directory.GetFiles(_tempDirectory))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveNoteCommand_DisabledWhenTitleIsEmptyOrWhitespace()
    {
        var vm = new MainWindowViewModel(_storage);

        Assert.False(vm.SaveNoteCommand.CanExecute(null));

        vm.Title = "   ";
        Assert.False(vm.SaveNoteCommand.CanExecute(null));

        vm.Title = "Zakupy";
        Assert.True(vm.SaveNoteCommand.CanExecute(null));
    }

    [Fact]
    public void SaveNote_CreatesNewNoteAndSelectsIt()
    {
        var vm = new MainWindowViewModel(_storage);
        vm.Title = "Lista zadań";
        vm.Content = "Kupić mleko i żółty ser";

        vm.SaveNoteCommand.Execute(null);

        var saved = Assert.Single(vm.Notes);
        Assert.Equal("Lista zadań", saved.Title);
        Assert.Equal("Kupić mleko i żółty ser", saved.Content);
        Assert.Same(saved, vm.SelectedNote);
        Assert.True(vm.DeleteNoteCommand.CanExecute(null));

        var loaded = _storage.LoadNotes();
        var persisted = Assert.Single(loaded.Notes);
        Assert.Equal("Lista zadań", persisted.Title);
        Assert.Equal("Kupić mleko i żółty ser", persisted.Content);
    }

    [Fact]
    public void SaveNote_UpdatesExistingNoteAndMovesItToTop()
    {
        var older = new Note
        {
            Title = "Starsza",
            Content = "Stara treść",
            UpdatedAt = DateTimeOffset.Now.AddDays(-1)
        };
        var newer = new Note
        {
            Title = "Nowsza",
            Content = "Nowsza treść",
            UpdatedAt = DateTimeOffset.Now.AddMinutes(-5)
        };
        _storage.SaveNotes([older, newer]);

        var vm = new MainWindowViewModel(_storage);
        vm.SelectedNote = vm.Notes[1];
        Assert.Equal("Starsza", vm.Title);

        vm.Title = "Starsza po edycji";
        vm.Content = "Nowa treść";
        vm.SaveNoteCommand.Execute(null);

        Assert.Equal(2, vm.Notes.Count);
        Assert.Equal("Starsza po edycji", vm.Notes[0].Title);
        Assert.Same(vm.Notes[0], vm.SelectedNote);

        var reloaded = _storage.LoadNotes();
        Assert.Equal(2, reloaded.Notes.Count);
        Assert.Equal("Starsza po edycji", reloaded.Notes[0].Title);
        Assert.Equal("Nowsza", reloaded.Notes[1].Title);
    }

    [Fact]
    public void SaveNote_FiveNotesInSequence_PersistsAllFiveWithNewestFirst()
    {
        var vm = new MainWindowViewModel(_storage);

        for (var i = 1; i <= 5; i++)
        {
            vm.NewNoteCommand.Execute(null);
            vm.Title = $"Wpis {i} - żółć";
            vm.Content = $"Linia 1 wpisu {i}\nLinia 2";
            vm.SaveNoteCommand.Execute(null);
        }

        Assert.Equal(5, vm.Notes.Count);
        Assert.Equal("Wpis 5 - żółć", vm.Notes[0].Title);
        Assert.Equal("Wpis 1 - żółć", vm.Notes[4].Title);

        var reloaded = new MainWindowViewModel(_storage);
        Assert.Equal(5, reloaded.Notes.Count);
        Assert.Equal("Wpis 5 - żółć", reloaded.Notes[0].Title);
        Assert.Equal("Wpis 1 - żółć", reloaded.Notes[4].Title);
    }

    [Fact]
    public void NewNote_ClearsSelectionAndEditorFields()
    {
        var vm = new MainWindowViewModel(_storage)
        {
            Title = "Notatka",
            Content = "Treść"
        };
        vm.SaveNoteCommand.Execute(null);

        vm.NewNoteCommand.Execute(null);

        Assert.Null(vm.SelectedNote);
        Assert.Equal(string.Empty, vm.Title);
        Assert.Equal(string.Empty, vm.Content);
        Assert.False(vm.DeleteNoteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteNote_RemovesSelectedNoteAndPersists()
    {
        var vm = new MainWindowViewModel(_storage)
        {
            Title = "Do usunięcia",
            Content = "Treść"
        };
        vm.SaveNoteCommand.Execute(null);

        vm.DeleteNoteCommand.Execute(null);

        Assert.Empty(vm.Notes);
        Assert.Null(vm.SelectedNote);
        Assert.Equal(string.Empty, vm.Title);
        Assert.Empty(_storage.LoadNotes().Notes);
    }

    [Fact]
    public void SaveNote_WhenFileIsReadOnly_ReportsErrorAndRecoversAfterUnlock()
    {
        var vm = new MainWindowViewModel(_storage)
        {
            Title = "Pierwsza",
            Content = "Treść"
        };
        vm.SaveNoteCommand.Execute(null);
        Assert.Equal("Zapisano", vm.StatusMessage);

        File.SetAttributes(_storage.FilePath, FileAttributes.ReadOnly);
        try
        {
            vm.NewNoteCommand.Execute(null);
            vm.Title = "Zablokowana";
            vm.Content = "Nie powinno się zapisać";
            vm.SaveNoteCommand.Execute(null);

            Assert.StartsWith("Nie udało się zapisać:", vm.StatusMessage);
            Assert.Single(vm.Notes);
        }
        finally
        {
            File.SetAttributes(_storage.FilePath, FileAttributes.Normal);
        }

        vm.SaveNoteCommand.Execute(null);

        Assert.Equal("Zapisano", vm.StatusMessage);
        Assert.Equal(2, vm.Notes.Count);
    }
}
