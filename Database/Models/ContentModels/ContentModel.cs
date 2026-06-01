using System.ComponentModel.DataAnnotations;

namespace Project_DU_Main_Console.Database.Models;

public class ContentModel
{
    [Key]
    public string Id { get; set; }
    public string contentName { get; set; }
    public string? contentCategory { get; set; }
}