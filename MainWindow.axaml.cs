using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<NoteEntry> _notes = new();
    private readonly NoteStore? _noteStore;
    private bool _notesLoaded;

    public MainWindow()
    {
        InitializeComponent();

        NoteStore? noteStore = null;
        try
        {
            noteStore = new NoteStore(NoteStore.CreateDefaultPath());
            foreach (var note in noteStore.Load())
            {
                _notes.Add(note);
            }

            _notesLoaded = true;
        }
        catch (UnauthorizedAccessException)
        {
            StatusText.Text = "Brak uprawnień do odczytu pliku notatek.";
        }
        catch (SecurityException)
        {
            StatusText.Text = "System odmówił dostępu do pliku notatek.";
        }
        catch (DecoderFallbackException)
        {
            StatusText.Text = "Plik notatek nie zawiera poprawnego tekstu UTF-8.";
        }
        catch (InvalidDataException)
        {
            StatusText.Text = "Plik notatek ma nieprawidłowy format.";
        }
        catch (IOException)
        {
            StatusText.Text = "Nie udało się odczytać pliku notatek.";
        }

        _noteStore = noteStore;
        NotesList.ItemsSource = _notes;
        SaveButton.IsEnabled = _notesLoaded && !string.IsNullOrWhiteSpace(TitleTextBox.Text);
    }

    private void TitleTextBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        SaveButton.IsEnabled = _notesLoaded && !string.IsNullOrWhiteSpace(TitleTextBox.Text);
    }

    private void NotesList_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (NotesList.SelectedItem is not NoteEntry note)
        {
            PreviewTitleText.Text = string.Empty;
            PreviewDateText.Text = string.Empty;
            PreviewContentText.Text = string.Empty;
            return;
        }

        PreviewTitleText.Text = note.Title;
        PreviewDateText.Text = note.FormattedDate;
        PreviewContentText.Text = note.Content;
    }

    private void SaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var title = TitleTextBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            StatusText.Text = "Podaj tytuł notatki.";
            return;
        }

        if (title.Contains('\n') || title.Contains('\r'))
        {
            StatusText.Text = "Tytuł notatki musi być zapisany w jednej linii.";
            return;
        }

        if (!_notesLoaded || _noteStore is null)
        {
            StatusText.Text = "Nie można zapisać notatki przed wczytaniem pliku.";
            return;
        }

        var note = new NoteEntry(DateTime.Now, title, ContentTextBox.Text ?? string.Empty);
        try
        {
            var updatedNotes = _notes.ToList();
            updatedNotes.Insert(0, note);
            _noteStore.Save(updatedNotes);
        }
        catch (UnauthorizedAccessException)
        {
            StatusText.Text = "Brak uprawnień do zapisu pliku notatek.";
            return;
        }
        catch (SecurityException)
        {
            StatusText.Text = "System odmówił dostępu do pliku notatek.";
            return;
        }
        catch (DecoderFallbackException)
        {
            StatusText.Text = "Plik notatek nie zawiera poprawnego tekstu UTF-8.";
            return;
        }
        catch (InvalidDataException)
        {
            StatusText.Text = "Plik notatek ma nieprawidłowy format.";
            return;
        }
        catch (IOException)
        {
            StatusText.Text = "Nie udało się zapisać notatki. Sprawdź dostępność pliku i wolne miejsce.";
            return;
        }

        _notes.Insert(0, note);
        NotesList.SelectedItem = note;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
        StatusText.Text = "Zapisano notatkę.";
    }
}