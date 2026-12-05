using JobBank.Management.Abstraction;
using JobBank.Models.Identity;
using JobBank.ModelsDTO;
using JobBank.Services;
using JobBank.Services.Abstraction;
using JobBank.Services.Services.Abstraction;
using JobBank.StartUpServices;
using System.Security.Cryptography;

namespace JobBank.Management
{
    public class LLMManager(
        PrompService _prompService,
        ILLMProvider _llmProvider,
        IUserRepository _userRepository,
        IIdentityService _identityService) : ILLMManager
    {
        private const string DefaultVersion = "v1";

        public async Task<TargetModelDTO?> GetTargetModelAsync(string? userId = null)
        {
            var user = await GetUserAsync(userId);

            if (HasValidUserKey(user))
            {
                var systemKey = _prompService.APIKeyEncryptionKayName;
                if (string.IsNullOrEmpty(systemKey))
                {
                    throw new InvalidOperationException("User CipherText exists but no master key is configured.");
                }

                var masterKey = ApiKeyEncryptor.GetMasterKey(systemKey);

                try
                {
                    return new TargetModelDTO
                    {
                        ApiKey = ApiKeyEncryptor.Decrypt(user!.CipherText, user.Nonce, user.Tag, masterKey),
                        LLModel = user.LLModel,
                        UserId = user.Id,
                        Version = user.Version
                    };
                }
                catch (CryptographicException)
                {
                    return null;
                }
            }

            return new TargetModelDTO
            {
                ApiKey = _llmProvider.GetApiKey() ?? string.Empty,
                LLModel = _prompService.LLMModel,
                UserId = user?.Id ?? string.Empty,
                Version = DefaultVersion
            };
        }

        public async Task<bool> IsAvailableAsync(string? userId = null)
        {
            return await UserHasValidPrivateKeyAsync(userId) || _llmProvider.IsAvailable;
        }

        public async Task<bool> UserHasValidPrivateKeyAsync(string? userId)
        {
            var user = await GetUserAsync(userId);
            return HasValidUserKey(user);
        }

        private Task<JobBankUser?> GetUserAsync(string? userId)
        {
            return !string.IsNullOrEmpty(userId)
                ? _userRepository.GetUserByIdAsync(userId)
                : _identityService.GetCurrentUserDetailsAsync();
        }

        // Unified the two duplicate validation methods into one
        private static bool HasValidUserKey(JobBankUser? user)
        {
            return user is not null &&
                   !string.IsNullOrEmpty(user.CipherText) &&
                   !string.IsNullOrEmpty(user.Nonce) &&
                   !string.IsNullOrEmpty(user.Tag) &&
                   !string.IsNullOrEmpty(user.LLModel) &&
                   !string.IsNullOrEmpty(user.Version);
        }
    }
}