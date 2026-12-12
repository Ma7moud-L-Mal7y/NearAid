using System.Net.Http.Headers;
using System.Net.Http.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;
using NearAid.Shared.DTOs;

namespace NearAid.ViewModels;

public partial class AuthenticationViewModel : ObservableObject
{
    private static readonly FilePickerFileType DocumentFileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, ["application/pdf", "image/jpeg", "image/png"] },
        { DevicePlatform.WinUI, [".pdf", ".jpg", ".jpeg", ".png"] },
        { DevicePlatform.iOS, ["public.pdf", "public.jpeg", "public.png"] },
        { DevicePlatform.MacCatalyst, ["public.pdf", "public.jpeg", "public.png"] }
    });

    private readonly INavigationService _navigation;
    private readonly ISessionService _session;
    private readonly IDialogService _dialogs;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public AuthenticationViewModel(
        INavigationService navigation,
        ISessionService session,
        IDialogService dialogs)
    {
        _navigation = navigation;
        _session = session;
        _dialogs = dialogs;
    }

    [ObservableProperty] private int _uploadedCount;
    [ObservableProperty] private bool _canSubmit;
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private Task ScanId() => PickAndUploadDocumentAsync("ID document");

    [RelayCommand]
    private Task AddCertifications() => PickAndUploadDocumentAsync("Certification");

    [RelayCommand]
    private Task StartSkillTest() =>
        _dialogs.ConfirmAsync("Skill Verification", "Your uploaded credentials will be reviewed and assigned a medic level by an admin.", "OK", "Close");

    [RelayCommand]
    private async Task Submit()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            await _session.LoadSessionAsync();
            if (string.IsNullOrWhiteSpace(_session.Token))
            {
                ErrorMessage = "Please sign in as a Medic first.";
                return;
            }

            using var req = new HttpRequestMessage(HttpMethod.Get, $"{ApiConfig.BaseUrl}/api/medic/status");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.Token);
            using var resp = await _http.SendAsync(req);

            if (resp.IsSuccessStatusCode)
            {
                var status = await resp.Content.ReadFromJsonAsync<MedicStatusResponse>();
                if (status is not null)
                {
                    await _dialogs.ConfirmAsync(
                        "Verification Status",
                        $"Status: {status.Status}\nDocuments uploaded: {status.DocumentCount}\nLevel: {status.AssignedLevel}",
                        "Continue",
                        "Stay");
                }
            }

            await _navigation.GoToAsync($"//{Routes.MedicView}");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not check verification status: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PickAndUploadDocumentAsync(string label)
    {
        if (IsBusy) return;
        ErrorMessage = string.Empty;

        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = $"Select {label} (PDF, JPG, or PNG)",
                FileTypes = DocumentFileTypes
            });

            if (file is null) return;

            IsBusy = true;
            await _session.LoadSessionAsync();
            if (string.IsNullOrWhiteSpace(_session.Token))
            {
                ErrorMessage = "Please sign in as a Medic before uploading documents.";
                return;
            }

            await using var stream = await file.OpenReadAsync();
            using var content = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
            content.Add(fileContent, "file", file.FileName);

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiConfig.BaseUrl}/api/medic/documents")
            {
                Content = content
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.Token);

            using var resp = await _http.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
            {
                ErrorMessage = $"Upload failed ({(int)resp.StatusCode}).";
                return;
            }

            UploadedCount++;
            CanSubmit = UploadedCount > 0;
            await _dialogs.ConfirmAsync("Uploaded", $"{label} uploaded ({file.FileName}).", "OK", "Close");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Upload error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
