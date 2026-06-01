namespace Project_DU_Main_Console.Database.Models;

public class ContentProfileModel : ContentModel
{
    public string contentProfileJson { get; set; }
    public List<string> contentMediaIDList { get; set; } = new ();
}