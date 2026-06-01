using Project_DU_Main_Console.Database.Models;

namespace Project_DU_Main_Console.Core;

public enum ContentType
{
    Profile,
    Media
}

public class ContentMeta
{
    /// <summary>
    /// Unique identifier for the content
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Time the content was created
    /// </summary>
    public DateTime TimeCreated { get; set; }

    /// <summary>
    /// Time the content was last updated
    /// </summary>
    public DateTime LastUpdated { get; set; }
    
    /// <summary>
    /// Name of the content
    /// </summary>
    public string? _contentName { get; set; }
    
    /// <summary>
    /// Type of content (Profile, Media, etc.)
    /// </summary>
    public string? _contentType { get; set; }
    
    /// <summary>
    /// Reference to the profile content model if this content is of type Profile
    /// </summary>
    public ContentProfileModel? _contentProfileObject { get; set; }
    
    /// <summary>
    /// Reference to the media content model if this content is of type Media
    /// </summary>
    public ContentMediaModel? _contentMediaObject { get; set; }
    
    /// <summary>
    /// Reference to the media model associated with this content
    /// </summary>
    public MediaModel? _mediaObject { get; set; }
}