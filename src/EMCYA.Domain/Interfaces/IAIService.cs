namespace EMCYA.Domain.Interfaces;

public interface IAIService
{
    Task<string> GenerateResponseAsync(string prompt);
}
