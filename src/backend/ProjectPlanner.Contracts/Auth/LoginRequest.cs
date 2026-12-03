namespace ProjectPlanner.Contracts.Auth;

public sealed record LoginRequest
{
    /// <summary>
    /// Unique identifier login user (mis. kode user seperti <c>0122.4656k</c>).
    /// Berlaku sebagai identifier utama; <see cref="Email"/> bersifat opsional
    /// sebagai alternatif bila <c>UserId</c> kosong.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Password { get; set; } = string.Empty;
}
