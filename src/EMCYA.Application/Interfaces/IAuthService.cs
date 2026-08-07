using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResultDto> LoginAsync(LoginDto dto);
}
