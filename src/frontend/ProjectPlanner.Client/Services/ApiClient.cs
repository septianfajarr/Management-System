using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Auth;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Client.Services;

/// <summary>
/// Pemanggil endpoint autentikasi. Endpoint yang memakai cookie (antiforgery,
/// login, refresh, logout) dikirim dengan credentials <c>include</c>; endpoint
/// bearer seperti <c>/me</c> tidak, agar cocok dengan policy CORS default.
/// </summary>
public sealed class ApiClient
{
    private const string AntiforgeryHeaderName = "X-CSRF-TOKEN";
    private const string DefaultErrorMessage = "Something went wrong. Please try again.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<AntiforgeryResponse> GetAntiforgeryAsync(CancellationToken cancellationToken = default)
        => SendAsync<AntiforgeryResponse>(
            HttpMethod.Get,
            "api/auth/antiforgery",
            request: null,
            accessToken: null,
            antiforgeryToken: null,
            includeCredentials: true,
            cancellationToken);

    public Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
        => SendAsync<LoginResponse>(
            HttpMethod.Post,
            "api/auth/login",
            request,
            accessToken: null,
            antiforgeryToken: null,
            includeCredentials: true,
            cancellationToken);

    public Task<RefreshResponse> RefreshAsync(
        string antiforgeryToken,
        CancellationToken cancellationToken = default)
        => SendAsync<RefreshResponse>(
            HttpMethod.Post,
            "api/auth/refresh",
            request: null,
            accessToken: null,
            antiforgeryToken,
            includeCredentials: true,
            cancellationToken);

    public Task<MeResponse> GetMeAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
        => SendAsync<MeResponse>(
            HttpMethod.Get,
            "api/auth/me",
            request: null,
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    /// <summary>
    /// Logout tidak mengirim access token: endpoint mencabut refresh token dari
    /// cookie, sehingga token antiforgery anonim dari login tetap valid.
    /// </summary>
    public Task LogoutAsync(
        string antiforgeryToken,
        CancellationToken cancellationToken = default)
        => SendWithoutDataAsync(
            HttpMethod.Post,
            "api/auth/logout",
            accessToken: null,
            antiforgeryToken,
            includeCredentials: true,
            cancellationToken);

    public Task<PagedResponse<ProjectSummaryResponse>> GetProjectsAsync(
        string accessToken,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
        => SendAsync<PagedResponse<ProjectSummaryResponse>>(
            HttpMethod.Get,
            $"api/projects?page={page}&pageSize={pageSize}",
            request: null,
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    public Task<ProjectResponse> CreateProjectAsync(
        string accessToken,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
        => SendAsync<ProjectResponse>(
            HttpMethod.Post,
            "api/projects",
            request,
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    public Task<ProjectResponse> UpdateProjectAsync(
        string accessToken,
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default)
        => SendAsync<ProjectResponse>(
            HttpMethod.Put,
            $"api/projects/{projectId}",
            request,
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    public Task ArchiveProjectAsync(
        string accessToken,
        Guid projectId,
        CancellationToken cancellationToken = default)
        => SendWithoutDataAsync(
            HttpMethod.Post,
            $"api/projects/{projectId}/archive",
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    public Task RestoreProjectAsync(
        string accessToken,
        Guid projectId,
        CancellationToken cancellationToken = default)
        => SendWithoutDataAsync(
            HttpMethod.Post,
            $"api/projects/{projectId}/restore",
            accessToken,
            antiforgeryToken: null,
            includeCredentials: false,
            cancellationToken);

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string relativeUrl,
        object? request,
        string? accessToken,
        string? antiforgeryToken,
        bool includeCredentials,
        CancellationToken cancellationToken)
        where T : class
    {
        using var message = CreateMessage(
            method,
            relativeUrl,
            request,
            accessToken,
            antiforgeryToken,
            includeCredentials);
        using var response = await SendMessageAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        var envelope = await response.Content
            .ReadFromJsonAsync<ApiEnvelope<T>>(JsonOptions, cancellationToken);

        if (envelope?.Data is null)
        {
            throw new ApiException(
                "api.invalid_response",
                "Respons server tidak dapat dibaca.");
        }

        return envelope.Data;
    }

    private static HttpRequestMessage CreateMessage(
        HttpMethod method,
        string relativeUrl,
        object? request,
        string? accessToken,
        string? antiforgeryToken,
        bool includeCredentials)
    {
        var message = new HttpRequestMessage(method, relativeUrl)
        {
            Content = request is null ? null : JsonContent.Create(request, options: JsonOptions),
        };

        if (includeCredentials)
        {
            // Hanya endpoint auth yang memakai cookie memerlukan ini; policy CORS
            // default tidak mengizinkan credentials.
            message.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        }

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (!string.IsNullOrWhiteSpace(antiforgeryToken))
        {
            message.Headers.Add(AntiforgeryHeaderName, antiforgeryToken);
        }

        return message;
    }

    private async Task<HttpResponseMessage> SendMessageAsync(
        HttpRequestMessage message,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.SendAsync(message, cancellationToken);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(
                "api.timeout",
                "The server did not respond in time. Please try again.");
        }
        catch (HttpRequestException)
        {
            throw new ApiException(
                "api.unreachable",
                "Unable to reach the server. Check the connection and try again.");
        }
    }

    public async Task SendWithoutDataAsync(
        HttpMethod method,
        string relativeUrl,
        string? accessToken,
        string? antiforgeryToken,
        bool includeCredentials,
        CancellationToken cancellationToken)
    {
        using var message = CreateMessage(
            method,
            relativeUrl,
            null,
            accessToken,
            antiforgeryToken,
            includeCredentials);
        using var response = await SendMessageAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }
    }

    private static async Task<ApiException> CreateExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return new ApiException(
                "api.rate_limited",
                "Too many attempts. Please wait a moment and try again.",
                (int)response.StatusCode);
        }

        try
        {
            var problem = await response.Content
                .ReadFromJsonAsync<ApiProblem>(JsonOptions, cancellationToken);

            if (problem is not null && !string.IsNullOrWhiteSpace(problem.Code))
            {
                return new ApiException(
                    problem.Code,
                    problem.Detail ?? problem.Title ?? DefaultErrorMessage,
                    (int)response.StatusCode);
            }
        }
        catch (JsonException)
        {
            // Body bukan ProblemDetails; pakai pesan generik di bawah.
        }

        return new ApiException(
            "api.error",
            DefaultErrorMessage,
            (int)response.StatusCode);
    }

    private sealed record ApiEnvelope<T>(bool Success, string Code, string Message, T? Data)
        where T : class;

    private sealed record ApiProblem(string? Code, string? Title, string? Detail, int? Status);
}
