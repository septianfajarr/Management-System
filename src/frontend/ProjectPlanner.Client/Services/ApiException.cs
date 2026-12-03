namespace ProjectPlanner.Client.Services;

/// <summary>
/// Kegagalan yang berasal dari API (ProblemDetails) atau koneksi. Pesan sudah
/// siap ditampilkan ke pengguna; kode dipakai untuk penanganan khusus.
/// </summary>
public sealed class ApiException : Exception
{
    public ApiException(string code, string message, int? statusCode = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    public string Code { get; }

    public int? StatusCode { get; }

    public bool IsUnauthorized => StatusCode == 401;
}
