namespace Project_DU_Main_Console.Core
{
    public class Config
    {
        /// <summary>
        /// Unique identifier for this server instance
        /// </summary>
        public Guid serverID = Guid.Empty;

        /// <summary>
        /// Display name for this server instance
        /// </summary>
        public string serverDisplayName = "";

        /// <summary>
        /// Allowed origin URLs for CORS
        /// </summary>
        public string[] serverOriginUrl = Array.Empty<string>();

        /// <summary>
        /// Get the server's unique identifier
        /// </summary>
        public Guid GetServerID() => serverID;

        /// <summary>
        /// Get the server's display name
        /// </summary>
        public string GetServerDisplayName() => serverDisplayName;

        /// <summary>
        /// Get the allowed origin URLs for CORS
        /// </summary>
        public string[] GetServerOriginUrl() => serverOriginUrl;
    }
} 