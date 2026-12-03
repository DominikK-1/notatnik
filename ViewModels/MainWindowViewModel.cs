using System;
using System.Collections.ObjectModel;
using System.Linq;
using notatnik.Models;
using notatnik.Services;

namespace notatnik.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly INoteStorage _storage;
    private Note? _selectedNote;
    private string _title = string.Empty;
    private string _content = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isUpdatingSelection;

    public MainWindowViewModel()
        : this(new NoteStorage())
    {
    }

    public MainWindowViewModel(INoteStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));

        NewNoteCommand = new RelayCommand(NewNote);
        DeleteNoteCommand = new RelayCommand(DeleteNote, () => SelectedNote is not null);
        SaveNoteCommand = new RelayCommand(SaveNote, () => !string.IsNullOrWhiteSpace(Title));

        LoadNotes();
    }

    public ObservableCollection<Note> Notes { get; } = [];

    public Note? SelectedNote
    {
        get => _selectedNote;
        set
        {
            if (!SetProperty(ref _selectedNote, value))
            {
                return;
            }

            DeleteNoteCommand.RaiseCanExecuteChanged();

            if (_isUpdatingSelection)
            {
                return;
            }

            if (value is not null)
            {
                Title = value.Title;
                Content = value.Content;
                StatusMessage = $"Edytujesz: „{value.Title}”.";
            }
        }
    }

    public string Title
    {
        get => _title;
        set
        {
            if (SetProperty(ref _title, value))
            {
                SaveNoteCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(IsTitleMissing));
            }
        }
    }

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsTitleMissing => string.IsNullOrWhiteSpace(Title);

    public RelayCommand NewNoteCommand { get; }
    public RelayCommand DeleteNoteCommand { get; }
    public RelayCommand SaveNoteCommand { get; }

    private void LoadNotes()
    {
        var result = _storage.LoadNotes();

        Notes.Clear();
        foreach (var note in result.Notes.OrderByDescending(n => n.UpdatedAt))
        {
            Notes.Add(note);
        }

        if (!string.IsNullOrEmpty(result.ErrorMessage))
        {
            StatusMessage = result.ErrorMessage;
            return;
        }

        StatusMessage = Notes.Count > 0
            ? $"Wczytano notatki: {Notes.Count}."
            : "Brak zapisanych notatek.";
    }

    private void NewNote()
    {
        _isUpdatingSelection = true;
        try
        {
            SelectedNote = null;
            Title = string.Empty;
            Content = string.Empty;
            StatusMessage = "Nowa notatka.";
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void SaveNote()
    {
        var trimmedTitle = Title.Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle))
        {
            StatusMessage = "Podaj tytuł notatki przed zapisem.";
            return;
        }

        var content = Content ?? string.Empty;

        _isUpdatingSelection = true;
        Note? addedNote = null;
        Note? editedNote = null;
        string? previousTitle = null;
        string? previousContent = null;
        DateTimeOffset previousUpdatedAt = default;
        var previousIndex = -1;

        try
        {
            if (SelectedNote is not null)
            {
                editedNote = SelectedNote;
                previousTitle = editedNote.Title;
                previousContent = editedNote.Content;
                previousUpdatedAt = editedNote.UpdatedAt;
                previousIndex = Notes.IndexOf(editedNote);

                editedNote.Title = trimmedTitle;
                editedNote.Content = content;
                editedNote.UpdatedAt = DateTimeOffset.Now;

                if (previousIndex > 0)
                {
                    Notes.Move(previousIndex, 0);
                }

                SelectedNote = editedNote;
                OnPropertyChanged(nameof(SelectedNote));
            }
            else
            {
                addedNote = new Note
                {
                    Id = Guid.NewGuid(),
                    Title = trimmedTitle,
                    Content = content,
                    UpdatedAt = DateTimeOffset.Now
                };

                Notes.Insert(0, addedNote);
                SelectedNote = addedNote;
            }

            Title = trimmedTitle;
            _storage.SaveNotes(Notes);
            StatusMessage = "Zapisano";
        }
        catch (Exception ex)
        {
            if (addedNote is not null)
            {
                Notes.Remove(addedNote);
                SelectedNote = null;
            }
            else if (editedNote is not null && previousTitle is not null && previousContent is not null)
            {
                editedNote.Title = previousTitle;
                editedNote.Content = previousContent;
                editedNote.UpdatedAt = previousUpdatedAt;

                var currentIndex = Notes.IndexOf(editedNote);
                if (previousIndex >= 0 && currentIndex >= 0 && currentIndex != previousIndex)
                {
                    Notes.Move(currentIndex, previousIndex);
                }

                SelectedNote = editedNote;
            }

            StatusMessage = $"Nie udało się zapisać: {ex.Message}";
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void DeleteNote()
    {
        if (SelectedNote is null)
        {
            return;
        }

        _isUpdatingSelection = true;
        try
        {
            var noteToRemove = SelectedNote;
            var deletedTitle = noteToRemove.Title;

            Notes.Remove(noteToRemove);
            _storage.SaveNotes(Notes);

            SelectedNote = null;
            Title = string.Empty;
            Content = string.Empty;
            StatusMessage = $"Usunięto notatkę „{deletedTitle}”.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Błąd usuwania: {ex.Message}";
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }
}
