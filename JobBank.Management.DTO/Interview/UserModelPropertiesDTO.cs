namespace JobBank.Management.DTO.Interview
{
    public class UserModelPropertiesDTO
    {
        public string UserId { get; set; } = string.Empty;

        public string? CipherText { get; set; }

        public string? Nonce { get; set; }

        public string? Tag { get; set; }

        public string? LLModel { get; set; }

        public string? Version { get; set; }

        public bool HasValidUserKey => 
            !string.IsNullOrEmpty(CipherText) && 
            !string.IsNullOrEmpty(Nonce) && 
            !string.IsNullOrEmpty(Tag) && 
            !string.IsNullOrEmpty(LLModel) && 
            !string.IsNullOrEmpty(Version);
    }    
}
