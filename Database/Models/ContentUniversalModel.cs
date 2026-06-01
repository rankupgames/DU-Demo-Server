using System.ComponentModel.DataAnnotations;

using Project_DU_Main_Console.Core;

namespace Project_DU_Main_Console.Database.Models;

public class ContentUniversalModel
{
    /// <summary>
    /// Unique identifier for the content
    /// </summary>
    [Key]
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
    public string contentName { get; set; }
    
    /// <summary>
    /// Type of content (Profile, Media, etc.)
    /// </summary>
    public ContentType? contentType { get; set; }

    /// <summary>
    /// JSON representation of the content data
    /// </summary>
    public string? contentJson { get; set; }
}