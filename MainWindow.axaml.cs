using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using notatnik.Models;
using notatnik.Services;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly NoteStorage _storage;
    private readonly ObservableCollection<Note> _notes = [];
    private bool _isUpdatingSelection;

    public MainWindow()
    {
        InitializeComponent();

        _storage = new NoteStorage();
        NotesListBox.ItemsSource = _notes;
        LoadNotesFromFile();
    }

    private void LoadNotesFromFile()
    {
        var loaded = _storage.LoadNotes()
            .OrderByDescending(n => n.UpdatedAt);

        _notes.Clear();
        foreach (var note in loaded)
        {
            _notes.Add(note);
        }

        StatusTextBlock.Text = _notes.Count > 0
            ? $"Wczytano notatki: {_notes.Count} (plik: {_storage.FilePath})"
            : $"Brak zapisanych notatek (plik: {_storage.FilePath})";
    }

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        var title = TitleTextBox.Text?.Trim() ?? string.Empty;
        var content = ContentTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            StatusTextBlock.Text = "Podaj tytuł notatki przed zapisem.";
            TitleTextBox.Focus();
            return;
        }

        _isUpdatingSelection = true;
        try
        {
            if (NotesListBox.SelectedItem is Note existingNote)
            {
                existingNote.Title = title;
                existingNote.Content = content;
                existingNote.UpdatedAt = DateTime.Now;

                var currentIndex = _notes.IndexOf(existingNote);
                if (currentIndex > 0)
                {
                    _notes.Move(currentIndex, 0);
                }
                else
                {
                    // Odśwież element na liście, aby zaktualizować tytuł i datę w UI
                    _notes[0] = existingNote;
                }

                NotesListBox.SelectedItem = existingNote;
            }
            else
            {
                var newNote = new Note
                {
                    Title = title,
                    Content = content,
                    UpdatedAt = DateTime.Now
                };

                _notes.Insert(0, newNote);
                NotesListBox.SelectedItem = newNote;
            }

            _storage.SaveNotes(_notes);
            DeleteButton.IsEnabled = NotesListBox.SelectedItem is not null;
            StatusTextBlock.Text = $"Zapisano notatkę „{title}”.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu: {ex.Message}";
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void NewNoteButton_Click(object? sender, RoutedEventArgs e)
    {
        _isUpdatingSelection = true;
        try
        {
            NotesListBox.SelectedItem = null;
            TitleTextBox.Text = string.Empty;
            ContentTextBox.Text = string.Empty;
            DeleteButton.IsEnabled = false;
            StatusTextBlock.Text = "Nowa notatka.";
            TitleTextBox.Focus();
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void DeleteButton_Click(object? sender, RoutedEventArgs e)
    {
        if (NotesListBox.SelectedItem is not Note selectedNote)
        {
            return;
        }

        _isUpdatingSelection = true;
        try
        {
            var deletedTitle = selectedNote.Title;
            _notes.Remove(selectedNote);
            _storage.SaveNotes(_notes);

            NotesListBox.SelectedItem = null;
            TitleTextBox.Text = string.Empty;
            ContentTextBox.Text = string.Empty;
            DeleteButton.IsEnabled = false;
            StatusTextBlock.Text = $"Usunięto notatkę „{deletedTitle}”.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd usuwania: {ex.Message}";
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void NotesListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingSelection)
        {
            return;
        }

        if (NotesListBox.SelectedItem is Note selectedNote)
        {
            TitleTextBox.Text = selectedNote.Title;
            ContentTextBox.Text = selectedNote.Content;
            DeleteButton.IsEnabled = true;
            StatusTextBlock.Text = $"Edytujesz: „{selectedNote.Title}”.";
        }
        else
        {
            DeleteButton.IsEnabled = false;
        }
    }
}
