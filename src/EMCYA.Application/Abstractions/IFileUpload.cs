namespace EMCYA.Application.Abstractions;

/// <summary>
/// Abstraction for uploaded file to avoid direct dependency on Microsoft.AspNetCore.Http
/// </summary>
public interface IFileUpload
{
    string FileName { get; }
    long Length { get; }
    Task CopyToAsync(Stream target, CancellationToken cancellationToken = default);
}
