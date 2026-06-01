using System.ComponentModel.DataAnnotations;

namespace Project_DU_Main_Console.Database.Models;

public class MediaModel
{
    /// <summary>
    /// Unique identifier for the media
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// Time the media was created
    /// </summary>
    public DateTime TimeCreated { get; set; }

    /// <summary>
    /// Time the media was last updated
    /// </summary>
    public DateTime LastUpdated { get; set; }
    
    /// <summary>
    /// Name of the media set this media belongs to
    /// </summary>
    public string mediaSetName { get; set; }
    
    /// <summary>
    /// Original name of the uploaded media file
    /// </summary>
    public string mediaUploadName { get; set; }

    /// <summary>
    /// Type of media (image, video, etc.)
    /// </summary>
    public string mediaType { get; set; }
    
    /// <summary>
    /// File extension of the media
    /// </summary>
    public string mediaExtension { get; set; }
    
    /// <summary>
    /// Base64 encoded string of the media data or path to the media file
    /// </summary>
    public string? mediaData { get; set; }

    /// <summary>
    /// Constructor for the MediaModel class
    /// </summary>
    public MediaModel()
    {
        TimeCreated = DateTime.Now;
        LastUpdated = DateTime.Now;
    }
}