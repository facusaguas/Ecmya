using EMCYA.Domain.Interfaces;

namespace EMCYA.Infrastructure.ExternalServices.AI;

public class AIServiceClient : IAIService
{
    private readonly HttpClient _httpClient;

    public AIServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateResponseAsync(string prompt)
    {
        // Implementar llamada al servicio de IA externo
        // Ejemplo: OpenAI, Azure OpenAI, AWS Bedrock, etc.
        throw new NotImplementedException("Configurar el proveedor de IA.");
    }
}
