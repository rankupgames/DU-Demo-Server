using System.ComponentModel.DataAnnotations;

namespace Project_DU_Main_Console.Database.Models;

public enum TemplateType
{
    Slides,
    InfoShowcase
}

public class TemplateModel
{
    /// <summary>
    /// Id of the template
    /// </summary>
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// Name of the template
    /// </summary>
    public string? TemplateName { get; set; }

    /// <summary>
    /// Type of template
    /// </summary>
    public string? TemplateType { get; set; }    
    
    /// <summary>
    /// Time the template was created   
    /// </summary>
    public DateTime TimeCreated { get; set; }

    /// <summary>
    /// Time the template was last updated
    /// </summary>
    public DateTime LastUpdated { get; set; }

    /// <summary>
    /// List of content ids in the template
    /// </summary>
    public List<string>? TemplateContentList { get; set; }
}