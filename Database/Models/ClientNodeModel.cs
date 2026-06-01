namespace Project_DU_Main_Console.Database.Models;

public class ClientNodeModel
{
    /// <summary>
    /// Unique identifier for the client node
    /// </summary>
    public Guid Id { get; set; }
    
    /// <summary>
    /// SignalR connection ID for the client
    /// </summary>
    public string ConnectionID { get; set; }
    
    /// <summary>
    /// Display name of the client node
    /// </summary>
    public string DisplayName { get; set; }
    
    /// <summary>
    /// Indicates whether the client is currently offline
    /// </summary>
    public bool IsOffline { get; set; } = false;
    
    /// <summary>
    /// ID of the screenshot media associated with this client node
    /// </summary>
    public string? ScreenshotMediaID { get; set; }
    
    /// <summary>
    /// ID of the template assigned to this client node
    /// </summary>
    public string? TemplateID { get; set; }
    
    /// <summary>
    /// Time when the client node was created
    /// </summary>
    public DateTime? TimeCreated { get; set; }
    
    /// <summary>
    /// Time when the client node was last updated
    /// </summary>
    public DateTime? LastUpdated { get; set; }
    
    /// <summary>
    /// Constructor for the ClientNodeModel
    /// </summary>
    public ClientNodeModel()
    {
        TimeCreated = DateTime.Now;
        LastUpdated = DateTime.Now;
    }
}