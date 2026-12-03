using ProjectPlanner.Contracts.Auth;

namespace ProjectPlanner.Client.Services;

/// <summary>
/// Menjalankan alur autentikasi di browser: login, rotasi token otomatis
/// sebelum access token kedaluwarsa, dan logout. Semua token disimpan di
/// memori melalui <see cref="AuthSession"/>.
/// </summary>
public sealed class AuthService : IAsyncDisposable
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MinimumRefreshDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

    private readonly ApiClient _apiClient;
    private readonly AuthSession _session;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private Timer? _refreshTimer;

    public AuthService(ApiClient apiClient, AuthSession session)
    {
        _apiClient = apiClient;
        _session = session;
    }

    /// <summary>
    /// Dipanggil sekali saat aplikasi dimuat. Refresh cookie HttpOnly mungkin
    /// masih berlaku, sehingga pengguna tidak perlu login ulang setelah reload.
    /// Kegagalan koneksi tidak menghentikan aplikasi; halaman login tetap tampil.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            await EnsureAntiforgeryAsync(CancellationToken.None);
            await RefreshAsync(CancellationToken.None);
        }
        catch (ApiException)
        {
            // Tidak ada sesi yang bisa dipulihkan (atau API belum siap).
        }
    }

    public async Task LoginAsync(string userId, string password, CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.LoginAsync(
            new LoginRequest { UserId = userId, Password = password },
            cancellationToken);

        _session.SignIn(
            response.User,
            response.AccessToken,
            response.ExpiresAt,
            response.AntiforgeryToken);

        ScheduleRefresh(response.ExpiresAt);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_session.IsAuthenticated)
            {
                var antiforgeryToken = await EnsureAntiforgeryAsync(cancellationToken);

                await _apiClient.LogoutAsync(
                    antiforgeryToken,
                    cancellationToken);
            }
        }
        catch (ApiException)
        {
            // Sesi lokal tetap harus berakhir meskipun server tidak dapat dihubungi.
        }
        finally
        {
            StopRefreshTimer();
            _session.SignOut();
        }
    }

    /// <summary>
    /// Menukar refresh cookie dengan access token baru. Mengembalikan
    /// <c>false</c> bila sesi tidak dapat dipulihkan.
    /// </summary>
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!await _refreshLock.WaitAsync(0, cancellationToken))
        {
            return _session.IsAuthenticated;
        }

        try
        {
            var antiforgeryToken = await EnsureAntiforgeryAsync(cancellationToken);
            var response = await _apiClient.RefreshAsync(antiforgeryToken, cancellationToken);

            _session.UpdateTokens(
                response.AccessToken,
                response.ExpiresAt,
                response.AntiforgeryToken);

            // Setelah reload halaman, token dipulihkan tetapi data user belum ada.
            if (_session.User is null)
            {
                var me = await _apiClient.GetMeAsync(response.AccessToken, cancellationToken);
                _session.UpdateUser(me.User);
            }

            ScheduleRefresh(response.ExpiresAt);
            return true;
        }
        catch (ApiException exception) when (exception.IsUnauthorized)
        {
            StopRefreshTimer();
            _session.SignOut();
            return false;
        }
        catch (ApiException)
        {
            // Gangguan sementara: coba lagi tanpa mengakhiri sesi.
            ScheduleRefresh(RetryDelay);
            return _session.IsAuthenticated;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        StopRefreshTimer();
        await _refreshLock.WaitAsync();
        _refreshLock.Release();
        _refreshLock.Dispose();
    }

    private async Task<string> EnsureAntiforgeryAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_session.AntiforgeryToken))
        {
            return _session.AntiforgeryToken;
        }

        var response = await _apiClient.GetAntiforgeryAsync(cancellationToken);
        _session.SetAntiforgeryToken(response.RequestToken);
        return response.RequestToken;
    }

    private void ScheduleRefresh(DateTimeOffset expiresAt)
    {
        var delay = expiresAt - DateTimeOffset.UtcNow - RefreshMargin;

        if (delay < MinimumRefreshDelay)
        {
            delay = MinimumRefreshDelay;
        }

        ScheduleRefresh(delay);
    }

    private void ScheduleRefresh(TimeSpan delay)
    {
        StopRefreshTimer();

        _refreshTimer = new Timer(
            _ => _ = RefreshFromTimerAsync(),
            state: null,
            dueTime: delay,
            period: Timeout.InfiniteTimeSpan);
    }

    private void StopRefreshTimer()
    {
        _refreshTimer?.Dispose();
        _refreshTimer = null;
    }

    private async Task RefreshFromTimerAsync()
    {
        try
        {
            await RefreshAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Timer tidak boleh membuat proses browser berhenti.
            ScheduleRefresh(RetryDelay);
        }
    }
}
