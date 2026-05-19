using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using AIWriter.Application.BotPreparation;
using AIWriter.Application.BotPreparation.Interfaces;
using AIWriter.Application.CharaCards;
using AIWriter.Application.Characters;
using AIWriter.Application.Characters.Interfaces;
using AIWriter.Application.Export.Interfaces;
using AIWriter.Application.Markdown;
using AIWriter.Desktop.Dialogs;
using AIWriter.Domain.Bots;
using AIWriter.Domain.Validation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIWriter.Desktop.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private static readonly JsonSerializerOptions ImportJsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions CharaCardJsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly IBotPreparationService botPreparationService;
    private readonly IBotExportService botExportService;
    private readonly ICharacterLibraryService characterLibraryService;
    private string? currentSavedCharacterId;
    private readonly CancellationTokenSource? markdownPreviewRefreshCancellationTokenSource;
    private bool isChangingEditorState;

    private readonly DispatcherTimer autoSaveTimer;
    private bool isApplyingEditorState;
    private bool isAutoSaving;

    public MainViewModel(IBotPreparationService botPreparationService, IBotExportService botExportService, ICharacterLibraryService characterLibraryService)
    {
        this.botPreparationService = botPreparationService;
        this.botExportService = botExportService;
        this.characterLibraryService = characterLibraryService;

        RefreshCharacterLibraryCommand = new AsyncRelayCommand(RefreshCharacterLibraryAsync);
        NewCharacterCommand = new AsyncRelayCommand(NewCharacterAsync);
        SaveCharacterCommand = new AsyncRelayCommand(SaveCharacterAsync);
        SaveCharacterAsCommand = new AsyncRelayCommand(SaveCharacterAsAsync);
        LoadSelectedCharacterCommand = new AsyncRelayCommand(LoadSelectedCharacterAsync);
        DeleteSelectedCharacterCommand = new AsyncRelayCommand(DeleteSelectedCharacterAsync);
        OpenCharacterLibraryFolderCommand = new RelayCommand(OpenCharacterLibraryFolder);
        ValidateCommand = new AsyncRelayCommand(ValidateAsync);
        ImportJsonCommand = new AsyncRelayCommand(ImportJsonAsync);
        ExportJsonCommand = new AsyncRelayCommand(ExportJsonAsync);
        ExportMarkdownCommand = new AsyncRelayCommand(ExportMarkdownAsync);
        AddAlternateGreetingCommand = new RelayCommand(AddAlternateGreeting);
        RemoveAlternateGreetingCommand = new RelayCommand<AlternateGreetingViewModel>(RemoveAlternateGreeting);
        AddLorebookEntryCommand = new RelayCommand(AddLorebookEntry);
        RemoveLorebookEntryCommand = new RelayCommand<LorebookEntryViewModel>(RemoveLorebookEntry);

        autoSaveTimer = new()
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        autoSaveTimer.Tick += AutoSaveTimerTick;
        CharacterSheet.PropertyChanged += PreviewSourcePropertyChanged;
        Scenario.PropertyChanged += PreviewSourcePropertyChanged;
        InitialMessage.PropertyChanged += PreviewSourcePropertyChanged;
        AlternateGreetings.CollectionChanged += AlternateGreetingsCollectionChanged;
        LorebookEntries.CollectionChanged += LorebookEntriesCollectionChanged;
        RefreshMarkdownPreviewImmediately();
        LoadCharacterLibraryOnStartup();
    }

    public CharacterSheetViewModel CharacterSheet { get; } = new();

    public ScenarioViewModel Scenario { get; } = new();

    public InitialMessageViewModel InitialMessage { get; } = new();

    public ObservableCollection<AlternateGreetingViewModel> AlternateGreetings { get; } = [];

    public ObservableCollection<LorebookEntryViewModel> LorebookEntries { get; } = [];

    public ObservableCollection<SavedCharacterViewModel> SavedCharacters { get; } = [];

    public ObservableCollection<ValidationIssueViewModel> ValidationIssues { get; } = [];

    public IAsyncRelayCommand RefreshCharacterLibraryCommand { get; }

    public IAsyncRelayCommand NewCharacterCommand { get; }

    public IAsyncRelayCommand SaveCharacterCommand { get; }

    public IAsyncRelayCommand SaveCharacterAsCommand { get; }

    public IAsyncRelayCommand LoadSelectedCharacterCommand { get; }

    public IAsyncRelayCommand DeleteSelectedCharacterCommand { get; }

    public IRelayCommand OpenCharacterLibraryFolderCommand { get; }

    public IAsyncRelayCommand ValidateCommand { get; }

    public IAsyncRelayCommand ImportJsonCommand { get; }

    public IAsyncRelayCommand ExportJsonCommand { get; }

    public IAsyncRelayCommand ExportMarkdownCommand { get; }

    public IRelayCommand AddAlternateGreetingCommand { get; }

    public IRelayCommand<AlternateGreetingViewModel> RemoveAlternateGreetingCommand { get; }

    public IRelayCommand AddLorebookEntryCommand { get; }

    public IRelayCommand<LorebookEntryViewModel> RemoveLorebookEntryCommand { get; }

    public string CharacterLibraryDirectoryPath => characterLibraryService.CharacterLibraryDirectoryPath;

    public SavedCharacterViewModel? SelectedSavedCharacter
    {
        get;
        set => SetProperty(ref field, value);
    }

    public bool HasUnsavedChanges
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public string TagsText
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                NotifyMarkdownPreviewChanged();
                MarkEditorDirty();
            }
        }
    } = string.Empty;

    public string LorebookTitle
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                NotifyMarkdownPreviewChanged();
                MarkEditorDirty();
            }
        }
    } = string.Empty;

    public string StatusMessage
    {
        get;
        set => SetProperty(ref field, value);
    } = "Ready.";

    public string FullMarkdownPreview
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    private async void LoadCharacterLibraryOnStartup() => await RefreshCharacterLibraryAsync();

    private async Task RefreshCharacterLibraryAsync()
    {
        try
        {
            IReadOnlyList<SavedCharacterSummary> savedCharacterSummaries = await characterLibraryService.ListAsync();
            SavedCharacters.Clear();

            foreach (SavedCharacterSummary savedCharacterSummary in savedCharacterSummaries)
            {
                SavedCharacterViewModel savedCharacterViewModel = new(savedCharacterSummary);
                SavedCharacters.Add(savedCharacterViewModel);
            }

            if (currentSavedCharacterId is not null)
            {
                SelectedSavedCharacter = SavedCharacters.FirstOrDefault(savedCharacterViewModel => savedCharacterViewModel.Id == currentSavedCharacterId);
            }
            else if (SelectedSavedCharacter is not null && SavedCharacters.All(savedCharacterViewModel => savedCharacterViewModel.Id != SelectedSavedCharacter.Id))
            {
                SelectedSavedCharacter = null;
            }

            OnPropertyChanged(nameof(CharacterLibraryDirectoryPath));
        }
        catch (Exception exception)
        {
            StatusMessage = $"Character library refresh failed. {exception.Message}";
        }
    }

    private async Task NewCharacterAsync()
    {
        bool canReplaceCurrentEditorState = await EnsureCanReplaceCurrentEditorStateAsync("start a new draft");

        if (!canReplaceCurrentEditorState)
        {
            return;
        }

        ApplyNewCharacterState();
    }
    
    private void ApplyNewCharacterState()
    {
        isApplyingEditorState = true;

        try
        {
            currentSavedCharacterId = null;
            CharacterSheet.Name = string.Empty;
            CharacterSheet.Details = string.Empty;
            CharacterSheet.DialogueExample = string.Empty;
            Scenario.Title = string.Empty;
            Scenario.Description = string.Empty;
            InitialMessage.Content = string.Empty;
            TagsText = string.Empty;
            LorebookTitle = string.Empty;

            ReplaceAlternateGreetings([]);
            ReplaceLorebookEntries([]);
            ValidationIssues.Clear();
            HasUnsavedChanges = false;
            StatusMessage = "Started a new draft.";
            autoSaveTimer.Stop();
            RefreshMarkdownPreviewImmediately();
        }
        finally
        {
            isApplyingEditorState = false;
        }
    }

    private async Task SaveCharacterAsync() => await SaveCurrentCharacterAsync(currentSavedCharacterId);

    private async Task SaveCharacterAsAsync() => await SaveCurrentCharacterAsync(null);

    private async Task SaveCurrentCharacterAsync(string? savedCharacterId)
    {
        autoSaveTimer.Stop();

        BotProfile botProfile = BuildBotProfile();
        SavedCharacterDocument savedCharacterDocument = await characterLibraryService.SaveAsync(savedCharacterId, botProfile);
        currentSavedCharacterId = savedCharacterDocument.Summary.Id;
        HasUnsavedChanges = false;

        await RefreshCharacterLibraryAsync();

        StatusMessage = $"Saved draft {savedCharacterDocument.Summary.Name}.";
    }

    private async Task LoadSelectedCharacterAsync()
    {
        if (SelectedSavedCharacter is null)
        {
            StatusMessage = "Select a saved character to load.";
            return;
        }

        bool canReplaceCurrentEditorState = await EnsureCanReplaceCurrentEditorStateAsync($"load {SelectedSavedCharacter.DisplayTitle}");

        if (!canReplaceCurrentEditorState)
        {
            return;
        }

        SavedCharacterDocument? savedCharacterDocument = await characterLibraryService.LoadAsync(SelectedSavedCharacter.Id);

        if (savedCharacterDocument is null)
        {
            StatusMessage = "Saved character could not be loaded.";
            await RefreshCharacterLibraryAsync();
            return;
        }

        ApplyEditorState(savedCharacterDocument.BotProfile, savedCharacterDocument.Summary.Id, false);
        ValidationIssues.Clear();
        StatusMessage = $"Loaded {savedCharacterDocument.Summary.Name}.";
    }

    private async Task DeleteSelectedCharacterAsync()
    {
        if (SelectedSavedCharacter is null)
        {
            StatusMessage = "Select a saved character to delete.";
            return;
        }

        Window? mainWindow = GetMainWindow();

        if (mainWindow is null)
        {
            StatusMessage = "Delete canceled. Main window was not available.";
            return;
        }

        string deletedCharacterId = SelectedSavedCharacter.Id;
        string deletedCharacterName = SelectedSavedCharacter.DisplayTitle;
        string confirmationMessage = currentSavedCharacterId == deletedCharacterId
            ? $"Delete \"{deletedCharacterName}\" from the saved library? The editor will stay open, but this draft will no longer have a saved copy."
            : $"Delete \"{deletedCharacterName}\" from the saved library? This cannot be undone.";

        ConfirmationDialogChoice confirmationDialogChoice = await ConfirmationDialog.ShowAsync(mainWindow, "Delete Saved Draft", confirmationMessage, "Delete",
            "Keep", "Cancel");
        
        if (confirmationDialogChoice != ConfirmationDialogChoice.Primary)
        {
            StatusMessage = "Delete canceled.";
            return;
        }

        await characterLibraryService.DeleteAsync(deletedCharacterId);

        if (currentSavedCharacterId == deletedCharacterId)
        {
            currentSavedCharacterId = null;
            HasUnsavedChanges = HasAutosaveContent();
        }

        SelectedSavedCharacter = null;
        await RefreshCharacterLibraryAsync();
        StatusMessage = $"Deleted {deletedCharacterName}.";
    }

    private void OpenCharacterLibraryFolder()
    {
        try
        {
            Directory.CreateDirectory(characterLibraryService.CharacterLibraryDirectoryPath);

            ProcessStartInfo processStartInfo = new()
            {
                FileName = characterLibraryService.CharacterLibraryDirectoryPath,
                UseShellExecute = true
            };

            Process.Start(processStartInfo);
        }
        catch (Exception exception)
        {
            StatusMessage = $"Could not open character library folder. {exception.Message}";
        }
    }

    private async Task ValidateAsync()
    {
        PrepareBotResult prepareBotResult = await PrepareCurrentBotAsync();
        StatusMessage = prepareBotResult.IsValid ? "Validation passed." : "Validation failed.";
    }

    private async Task ImportJsonAsync()
    {
        Window? mainWindow = GetMainWindow();

        if (mainWindow is null)
        {
            StatusMessage = "Import failed. Main window was not available.";

            return;
        }
        
        bool canReplaceCurrentEditorState = await EnsureCanReplaceCurrentEditorStateAsync("import a character card");

        if (!canReplaceCurrentEditorState)
        {
            return;
        }

        try
        {
            FilePickerOpenOptions filePickerOpenOptions = new()
            {
                Title = "Import JSON or PNG character card",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new("JSON or PNG")
                    {
                        Patterns = ["*.json", "*.png"],
                        MimeTypes = ["application/json", "image/png"]
                    }
                ]
            };

            IReadOnlyList<IStorageFile> selectedFiles = await mainWindow.StorageProvider.OpenFilePickerAsync(filePickerOpenOptions);

            if (selectedFiles.Count == 0)
            {
                return;
            }

            IStorageFile selectedFile = selectedFiles[0];
            await using Stream selectedFileStream = await selectedFile.OpenReadAsync();
            string? jsonContent = await ReadImportJsonContentAsync(selectedFile, selectedFileStream);

            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                StatusMessage = "Import failed. The selected file does not contain readable JSON or embedded character card metadata.";

                return;
            }

            ImportPayload importPayload = DeserializeImportPayload(jsonContent, selectedFile.Name);

            if (!importPayload.Success)
            {
                StatusMessage = "Import failed. The selected file does not match a supported AIWriter, Chara Card v2, or lorebook format.";

                return;
            }

            if (importPayload.BotProfile is not null)
            {
                ApplyBotProfile(importPayload.BotProfile);
                ValidationIssues.Clear();
                StatusMessage = $"Imported bot profile from {selectedFile.Name}";

                return;
            }

            if (importPayload.Lorebook is not null)
            {
                ApplyLorebook(importPayload.Lorebook);
                ValidationIssues.Clear();
                StatusMessage = $"Imported lorebook from {selectedFile.Name}";
            }
        }
        catch (Exception exception)
        {
            StatusMessage = $"Import failed. {exception.Message}";
        }
    }

    private Task ExportJsonAsync() => ExportAsync(ExportFormat.Json);

    private Task ExportMarkdownAsync() => ExportAsync(ExportFormat.Markdown);

    private async Task ExportAsync(ExportFormat exportFormat)
    {
        PrepareBotResult prepareBotResult = await PrepareCurrentBotAsync();

        if (!prepareBotResult.IsValid || prepareBotResult.PreparedBot is null)
        {
            StatusMessage = "Export blocked by validation errors.";

            return;
        }

        string exportedContent = botExportService.Export(prepareBotResult.PreparedBot, exportFormat);
        string exportDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AIWriter");
        Directory.CreateDirectory(exportDirectory);

        string extension = exportFormat == ExportFormat.Json ? ".json" : ".md";
        string fileName = $"{CreateSafeFileName(CharacterSheet.Name)}-{DateTimeOffset.Now:yyyyMMddHHmmss}{extension}";
        string filePath = Path.Combine(exportDirectory, fileName);

        await File.WriteAllTextAsync(filePath, exportedContent);

        StatusMessage = $"Exported {filePath}";
    }

    private static async Task<string?> ReadImportJsonContentAsync(IStorageFile selectedFile, Stream selectedFileStream)
    {
        string selectedFileExtension = Path.GetExtension(selectedFile.Name);

        if (selectedFileExtension.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            return await CharaCardPngReader.ReadEmbeddedJsonAsync(selectedFileStream);
        }

        using StreamReader selectedFileStreamReader = new(selectedFileStream);

        return await selectedFileStreamReader.ReadToEndAsync();
    }

    private async Task<PrepareBotResult> PrepareCurrentBotAsync()
    {
        BotProfile botProfile = BuildBotProfile();
        PrepareBotResult prepareBotResult = await botPreparationService.PrepareAsync(botProfile);

        ReplaceValidationIssues(prepareBotResult.Issues);

        return prepareBotResult;
    }

    private BotProfile BuildBotProfile()
    {
        List<LorebookEntry> lorebookEntries = [];

        lorebookEntries.AddRange(LorebookEntries.Where(lorebookEntryViewModel => !IsLorebookEntryEmpty(lorebookEntryViewModel))
            .Select(lorebookEntryViewModel => new { lorebookEntryViewModel, keywordsText = NormalizeString(lorebookEntryViewModel.KeywordsText) })
            .Select(arg => new LorebookEntry
            {
                Title = NormalizeString(arg.lorebookEntryViewModel.Title),
                Keywords =
                [
                    .. arg.keywordsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Where(keyword => !string.IsNullOrWhiteSpace(keyword))
                ],
                Description = NormalizeString(arg.lorebookEntryViewModel.Description)
            }));

        List<string> alternateGreetings = [];

        alternateGreetings.AddRange(AlternateGreetings.Select(alternateGreetingViewModel => NormalizeString(alternateGreetingViewModel.Content).Trim())
            .Where(alternateGreeting => !string.IsNullOrWhiteSpace(alternateGreeting)));

        string tagsText = NormalizeString(TagsText);

        List<string> tags =
        [
            .. tagsText
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
        ];

        BotProfile botProfile = new()
        {
            CharacterSheet = new()
            {
                Name = NormalizeString(CharacterSheet.Name),
                Details = NormalizeString(CharacterSheet.Details),
                DialogueExample = NormalizeString(CharacterSheet.DialogueExample)
            },
            Scenario = new()
            {
                Title = NormalizeString(Scenario.Title),
                Description = NormalizeString(Scenario.Description)
            },
            InitialMessage = new()
            {
                Content = NormalizeString(InitialMessage.Content)
            },
            Lorebook = new()
            {
                Title = NormalizeString(LorebookTitle),
                Entries = lorebookEntries
            },
            AlternateGreetings = alternateGreetings,
            Tags = tags
        };

        return botProfile;
    }

    private void ReplaceValidationIssues(IReadOnlyList<ValidationIssue> validationIssues)
    {
        ValidationIssues.Clear();

        foreach (ValidationIssue validationIssue in validationIssues)
        {
            ValidationIssueViewModel validationIssueViewModel = new()
            {
                Field = validationIssue.Field,
                Message = validationIssue.Message
            };

            ValidationIssues.Add(validationIssueViewModel);
        }
    }

    private void AddAlternateGreeting()
    {
        AlternateGreetingViewModel alternateGreetingViewModel = new();
        AlternateGreetings.Add(alternateGreetingViewModel);
    }

    private void RemoveAlternateGreeting(AlternateGreetingViewModel? alternateGreetingViewModel)
    {
        if (alternateGreetingViewModel is null)
        {
            return;
        }

        AlternateGreetings.Remove(alternateGreetingViewModel);
    }

    private void AddLorebookEntry()
    {
        LorebookEntryViewModel lorebookEntryViewModel = new();
        LorebookEntries.Add(lorebookEntryViewModel);
    }

    private void RemoveLorebookEntry(LorebookEntryViewModel? lorebookEntryViewModel)
    {
        if (lorebookEntryViewModel is null)
        {
            return;
        }

        LorebookEntries.Remove(lorebookEntryViewModel);
    }

    private void ApplyBotProfile(BotProfile botProfile)
    {
        isApplyingEditorState = true;

        try
        {
            CharacterSheet.Name = botProfile.CharacterSheet.Name;
            CharacterSheet.Details = botProfile.CharacterSheet.Details;
            CharacterSheet.DialogueExample = botProfile.CharacterSheet.DialogueExample;
            Scenario.Title = botProfile.Scenario.Title;
            Scenario.Description = botProfile.Scenario.Description;
            InitialMessage.Content = botProfile.InitialMessage.Content;
            TagsText = string.Join(", ", botProfile.Tags);
            LorebookTitle = botProfile.Lorebook.Title;

            ReplaceAlternateGreetings(botProfile.AlternateGreetings);
            ReplaceLorebookEntries(botProfile.Lorebook.Entries);
            ValidationIssues.Clear();
            HasUnsavedChanges = false;
            autoSaveTimer.Stop();
            OnPropertyChanged(nameof(FullMarkdownPreview));
        }
        finally
        {
            isApplyingEditorState = false;
        }
    }

    private void ApplyEditorState(BotProfile botProfile, string? savedCharacterId, bool hasUnsavedChanges)
    {
        isApplyingEditorState = true;
        isChangingEditorState = true;

        try
        {
            currentSavedCharacterId = savedCharacterId;
            CharacterSheet.Name = botProfile.CharacterSheet.Name;
            CharacterSheet.Details = botProfile.CharacterSheet.Details;
            CharacterSheet.DialogueExample = botProfile.CharacterSheet.DialogueExample;
            Scenario.Title = botProfile.Scenario.Title;
            Scenario.Description = botProfile.Scenario.Description;
            InitialMessage.Content = botProfile.InitialMessage.Content;
            TagsText = string.Join(", ", botProfile.Tags);
            LorebookTitle = botProfile.Lorebook.Title;

            ReplaceAlternateGreetings(botProfile.AlternateGreetings);
            ReplaceLorebookEntries(botProfile.Lorebook.Entries);
            ValidationIssues.Clear();
            HasUnsavedChanges = hasUnsavedChanges;
            autoSaveTimer.Stop();
            RefreshMarkdownPreviewImmediately();
        }
        finally
        {
            isChangingEditorState = false;
            isApplyingEditorState = false;
        }
    }

    private void ApplyLorebook(Lorebook lorebook)
    {
        isApplyingEditorState = true;

        try
        {
            LorebookTitle = lorebook.Title;
            ReplaceLorebookEntries(lorebook.Entries);
            HasUnsavedChanges = true;
            OnPropertyChanged(nameof(FullMarkdownPreview));
            autoSaveTimer.Stop();
            autoSaveTimer.Start();
        }
        finally
        {
            isApplyingEditorState = false;
        }
    }

    private void ReplaceAlternateGreetings(IReadOnlyList<string> alternateGreetings)
    {
        foreach (AlternateGreetingViewModel alternateGreetingViewModel in AlternateGreetings)
        {
            alternateGreetingViewModel.PropertyChanged -= PreviewSourcePropertyChanged;
        }

        AlternateGreetings.Clear();

        foreach (string alternateGreeting in alternateGreetings)
        {
            AlternateGreetingViewModel alternateGreetingViewModel = new()
            {
                Content = alternateGreeting
            };

            AlternateGreetings.Add(alternateGreetingViewModel);
        }
    }

    private void ReplaceLorebookEntries(IReadOnlyList<LorebookEntry> lorebookEntries)
    {
        foreach (LorebookEntryViewModel lorebookEntryViewModel in LorebookEntries)
        {
            lorebookEntryViewModel.PropertyChanged -= PreviewSourcePropertyChanged;
        }

        LorebookEntries.Clear();

        foreach (LorebookEntry lorebookEntry in lorebookEntries)
        {
            LorebookEntryViewModel lorebookEntryViewModel = new()
            {
                Title = lorebookEntry.Title,
                KeywordsText = string.Join(", ", lorebookEntry.Keywords),
                Description = lorebookEntry.Description
            };

            LorebookEntries.Add(lorebookEntryViewModel);
        }
    }

    private void AlternateGreetingsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs notifyCollectionChangedEventArgs)
    {
        if (notifyCollectionChangedEventArgs.OldItems != null)
        {
            foreach (object? oldItem in notifyCollectionChangedEventArgs.OldItems)
            {
                if (oldItem is AlternateGreetingViewModel alternateGreetingViewModel)
                {
                    alternateGreetingViewModel.PropertyChanged -= PreviewSourcePropertyChanged;
                }
            }
        }

        if (notifyCollectionChangedEventArgs.NewItems != null)
        {
            foreach (object? newItem in notifyCollectionChangedEventArgs.NewItems)
            {
                if (newItem is AlternateGreetingViewModel alternateGreetingViewModel)
                {
                    alternateGreetingViewModel.PropertyChanged += PreviewSourcePropertyChanged;
                }
            }
        }

        NotifyMarkdownPreviewChanged();
        MarkEditorDirty();
    }

    private void LorebookEntriesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs notifyCollectionChangedEventArgs)
    {
        if (notifyCollectionChangedEventArgs.OldItems != null)
        {
            foreach (object? oldItem in notifyCollectionChangedEventArgs.OldItems)
            {
                if (oldItem is LorebookEntryViewModel lorebookEntryViewModel)
                {
                    lorebookEntryViewModel.PropertyChanged -= PreviewSourcePropertyChanged;
                }
            }
        }

        if (notifyCollectionChangedEventArgs.NewItems != null)
        {
            foreach (object? newItem in notifyCollectionChangedEventArgs.NewItems)
            {
                if (newItem is LorebookEntryViewModel lorebookEntryViewModel)
                {
                    lorebookEntryViewModel.PropertyChanged += PreviewSourcePropertyChanged;
                }
            }
        }

        NotifyMarkdownPreviewChanged();
        MarkEditorDirty();
    }

    private void PreviewSourcePropertyChanged(object? sender, PropertyChangedEventArgs propertyChangedEventArgs)
    {
        NotifyMarkdownPreviewChanged();
        MarkEditorDirty();
    }

    private void NotifyMarkdownPreviewChanged()
    {
        OnPropertyChanged(nameof(FullMarkdownPreview));
        MarkCurrentDraftChanged();
    }

    private void MarkCurrentDraftChanged()
    {
        if (isApplyingEditorState)
        {
            return;
        }

        HasUnsavedChanges = true;

        try
        {
            if (!HasAutosaveContent())
            {
                return;
            }

            autoSaveTimer.Stop();
            autoSaveTimer.Start();
        }
        catch (Exception exception)
        {
            autoSaveTimer.Stop();
            StatusMessage = $"Autosave scheduling failed. {exception.Message}";
        }
    }

    private async void AutoSaveTimerTick(object? sender, EventArgs eventArgs)
    {
        autoSaveTimer.Stop();

        try
        {
            await AutoSaveCurrentCharacterAsync();
        }
        catch (Exception exception)
        {
            StatusMessage = $"Autosave failed. {exception.Message}";
        }
    }

    private async Task AutoSaveCurrentCharacterAsync()
    {
        try
        {
            if (isApplyingEditorState || isAutoSaving || !HasUnsavedChanges)
            {
                return;
            }

            if (!HasAutosaveContent())
            {
                return;
            }

            isAutoSaving = true;

            BotProfile botProfile = BuildBotProfile();
            SavedCharacterDocument savedCharacterDocument = await characterLibraryService.SaveAsync(currentSavedCharacterId, botProfile);
            currentSavedCharacterId = savedCharacterDocument.Summary.Id;
            HasUnsavedChanges = false;

            await RefreshCharacterLibraryAsync();

            StatusMessage = $"Autosaved draft {savedCharacterDocument.Summary.Name}.";
        }
        catch (Exception exception)
        {
            StatusMessage = $"Autosave failed. {exception.Message}";
        }
        finally
        {
            isAutoSaving = false;
        }
    }

    private bool HasAutosaveContent()
    {
        BotProfile botProfile = BuildBotProfile();

        if (!string.IsNullOrWhiteSpace(botProfile.CharacterSheet.Name))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.CharacterSheet.Details))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.CharacterSheet.DialogueExample))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.Scenario.Title))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.Scenario.Description))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.InitialMessage.Content))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(botProfile.Lorebook.Title))
        {
            return true;
        }

        if (botProfile.AlternateGreetings.Any(alternateGreeting => !string.IsNullOrWhiteSpace(alternateGreeting)))
        {
            return true;
        }

        return botProfile.Tags.Any(tag => !string.IsNullOrWhiteSpace(tag)) || botProfile.Lorebook.Entries.Any(lorebookEntry =>
            !string.IsNullOrWhiteSpace(lorebookEntry.Title) || !string.IsNullOrWhiteSpace(lorebookEntry.Description) ||
            lorebookEntry.Keywords.Any(keyword => !string.IsNullOrWhiteSpace(keyword)));
    }

    private void RefreshMarkdownPreviewImmediately()
    {
        markdownPreviewRefreshCancellationTokenSource?.Cancel();
        FullMarkdownPreview = BotMarkdownFormatter.Format(BuildBotProfile());
    }

    private void MarkEditorDirty()
    {
        if (isChangingEditorState)
        {
            return;
        }

        HasUnsavedChanges = true;
    }

    private static Window? GetMainWindow()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
        {
            return desktopLifetime.MainWindow;
        }

        return null;
    }

    private static ImportPayload DeserializeImportPayload(string jsonContent, string selectedFileName)
    {
        using JsonDocument jsonDocument = JsonDocument.Parse(jsonContent);

        if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
        {
            List<LorebookEntry>? lorebookEntries = JsonSerializer.Deserialize<List<LorebookEntry>>(jsonContent, ImportJsonSerializerOptions);

            if (lorebookEntries is null)
            {
                return ImportPayload.Failed;
            }

            return new()
            {
                Success = true,
                Lorebook = new()
                {
                    Title = Path.GetFileNameWithoutExtension(selectedFileName),
                    Entries = lorebookEntries
                }
            };
        }

        if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
        {
            return ImportPayload.Failed;
        }

        if (IsCharaCardV2Json(jsonDocument.RootElement))
        {
            CharaCardV2? charaCardV2 = JsonSerializer.Deserialize<CharaCardV2>(jsonContent, CharaCardJsonSerializerOptions);

            if (charaCardV2 is null)
            {
                return ImportPayload.Failed;
            }

            BotProfile charaCardBotProfile = BotProfileCharaCardV2Mapper.ToBotProfile(charaCardV2);

            return new()
            {
                Success = true,
                BotProfile = charaCardBotProfile
            };
        }

        if (HasJsonProperty(jsonDocument.RootElement, "botProfile") || HasJsonProperty(jsonDocument.RootElement, "BotProfile"))
        {
            PreparedBot? preparedBot = JsonSerializer.Deserialize<PreparedBot>(jsonContent, ImportJsonSerializerOptions);

            if (preparedBot?.BotProfile is null)
            {
                return ImportPayload.Failed;
            }

            return new()
            {
                Success = true,
                BotProfile = preparedBot.BotProfile
            };
        }

        if (HasJsonProperty(jsonDocument.RootElement, "entries") || HasJsonProperty(jsonDocument.RootElement, "Entries"))
        {
            Lorebook? lorebook = JsonSerializer.Deserialize<Lorebook>(jsonContent, ImportJsonSerializerOptions);

            if (lorebook is null)
            {
                return ImportPayload.Failed;
            }

            if (string.IsNullOrWhiteSpace(lorebook.Title))
            {
                lorebook = new()
                {
                    Title = Path.GetFileNameWithoutExtension(selectedFileName),
                    Entries = lorebook.Entries
                };
            }

            return new()
            {
                Success = true,
                Lorebook = lorebook
            };
        }

        BotProfile? botProfile = JsonSerializer.Deserialize<BotProfile>(jsonContent, ImportJsonSerializerOptions);

        if (botProfile is null)
        {
            return ImportPayload.Failed;
        }

        return new()
        {
            Success = true,
            BotProfile = botProfile
        };
    }

    private static bool HasJsonProperty(JsonElement jsonElement, string propertyName) => jsonElement.TryGetProperty(propertyName, out JsonElement _);

    private static bool IsCharaCardV2Json(JsonElement jsonElement)
    {
        if (jsonElement.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!jsonElement.TryGetProperty("data", out JsonElement dataElement))
        {
            return false;
        }

        if (dataElement.ValueKind != JsonValueKind.Object && dataElement.ValueKind != JsonValueKind.Null)
        {
            return false;
        }

        if (!jsonElement.TryGetProperty("spec", out JsonElement specElement))
        {
            return true;
        }

        if (specElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        string? spec = specElement.GetString();

        return string.IsNullOrWhiteSpace(spec) || spec.Equals("chara_card_v2", StringComparison.OrdinalIgnoreCase);
    }
    
    private async Task<bool> EnsureCanReplaceCurrentEditorStateAsync(string actionDescription)
    {
        if (!HasUnsavedChanges)
        {
            return true;
        }

        autoSaveTimer.Stop();

        Window? mainWindow = GetMainWindow();

        if (mainWindow is null)
        {
            StatusMessage = $"Cannot {actionDescription}. Main window was not available.";
            RestartAutoSaveIfNeeded();
            return false;
        }

        ConfirmationDialogChoice confirmationDialogChoice = await ConfirmationDialog.ShowAsync(mainWindow, "Unsaved Changes", $"You have unsaved changes. Save them before you {actionDescription}?", "Save",
            "Discard", "Cancel");
        
        if (confirmationDialogChoice == ConfirmationDialogChoice.Cancel)
        {
            StatusMessage = "Action canceled.";
            RestartAutoSaveIfNeeded();
            return false;
        }

        if (confirmationDialogChoice == ConfirmationDialogChoice.Secondary)
        {
            autoSaveTimer.Stop();
            return true;
        }

        bool didSave = await TrySaveCurrentCharacterBeforeReplacingEditorStateAsync();

        if (didSave)
        {
            return true;
        }

        RestartAutoSaveIfNeeded();
        return false;
    }

    private async Task<bool> TrySaveCurrentCharacterBeforeReplacingEditorStateAsync()
    {
        try
        {
            await SaveCurrentCharacterAsync(currentSavedCharacterId);
            return true;
        }
        catch (Exception exception)
        {
            StatusMessage = $"Save failed. {exception.Message}";
            return false;
        }
    }

    private void RestartAutoSaveIfNeeded()
    {
        if (!HasUnsavedChanges)
        {
            return;
        }

        if (!HasAutosaveContent())
        {
            return;
        }

        autoSaveTimer.Stop();
        autoSaveTimer.Start();
    }

    private static bool IsLorebookEntryEmpty(LorebookEntryViewModel? lorebookEntryViewModel)
    {
        if (lorebookEntryViewModel is null)
        {
            return true;
        }

        return string.IsNullOrWhiteSpace(lorebookEntryViewModel.Title) && string.IsNullOrWhiteSpace(lorebookEntryViewModel.KeywordsText) &&
               string.IsNullOrWhiteSpace(lorebookEntryViewModel.Description);
    }

    private static string CreateSafeFileName(string fileName)
    {
        string safeFileName = string.IsNullOrWhiteSpace(fileName) ? "bot" : fileName.Trim();

        return Path.GetInvalidFileNameChars().Aggregate(safeFileName, (current, invalidFileNameCharacter) => current.Replace(invalidFileNameCharacter, '-'));
    }

    private static string NormalizeString(string? value) => value ?? string.Empty;

    private sealed class ImportPayload
    {
        public static ImportPayload Failed { get; } = new();

        public bool Success { get; init; }

        public BotProfile? BotProfile { get; init; }

        public Lorebook? Lorebook { get; init; }
    }
}