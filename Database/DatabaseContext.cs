using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Project_DU_Main_Console.Core;
using Project_DU_Main_Console.Database.Models;

namespace Project_DU_Main_Console.Database;

public class DatabaseContext : DbContext
{
    
    /// <summary>
    /// Database table for storing client node information and connection details
    /// </summary>
    public DbSet<ClientNodeModel> ClientNodesDatabase { get; set; }
    
    
    #region Content Databases
    
    /// <summary>
    /// Database table for storing media files and their metadata
    /// </summary>
    public DbSet<MediaModel> MediaDatabase { get; set; }
    
    /// <summary>
    /// Database table for storing universal content items that can be displayed
    /// </summary>
    public DbSet<ContentUniversalModel> ContentDatabase { get; set; }
    
    /// <summary>
    /// Database table for storing display templates and their configurations
    /// </summary>
    public DbSet<TemplateModel> TemplateDatabase { get; set; }
    
    #endregion
    
    
    /// <summary>
    /// Constructor for the database context
    /// </summary>
    public DatabaseContext()
    {
        Database.EnsureCreated();
    }
    
    /// <summary>
    /// Configures the database context
    /// </summary>
    /// <param name="options"></param>
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var databasePath = Path.Combine(StorageConfig.DataPath, "LocalHostDatabase.sqlite");
        Program.TriggerLog($"Configuring Database Context with path: {databasePath}", LogLevel.Warning);
        options.UseSqlite($"Data Source={databasePath}");
    } 
    
    /// <summary>
    /// Configures the database model
    /// </summary>
    /// <param name="modelBuilder"></param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClientNodeModel>().ToTable("ClientNodesDatabase");
        modelBuilder.Entity<MediaModel>().ToTable("MediaDatabase");
        
        // creating the content model
        modelBuilder.Entity<ContentUniversalModel>().ToTable("ContentDatabase");
        modelBuilder.Entity<TemplateModel>().ToTable("TemplateDatabase");
    }
    
    /// <summary>
    /// Gets a client by its ID
    /// </summary>
    /// <param name="_clientID"></param>
    /// <returns></returns>
    public async Task<ClientNodeModel?> GetClientByID(string _clientID)
    {
        return await ClientNodesDatabase.FindAsync(Guid.Parse(_clientID));
    }

    /// <summary>
    /// Gets a client by its ID
    /// </summary>
    /// <param name="_clientID"></param>
    /// <returns></returns>
    public async Task<ClientNodeModel?> GetClientByID(Guid _clientID)
    {
        return await ClientNodesDatabase.FindAsync(_clientID);
    }

    /// <summary>
    /// Gets a client by its connection ID
    /// </summary>
    /// <param name="_connectionID"></param>
    /// <returns></returns>
    public async Task<ClientNodeModel?> GetClientByConnectionID(string _connectionID)
    {
        return await ClientNodesDatabase.FirstOrDefaultAsync(_client => _client.ConnectionID == _connectionID);
    }
    
    /// <summary>
    /// Gets a media object by its ID
    /// </summary>
    /// <param name="_mediaID"></param>
    /// <returns></returns>
    public async Task<MediaModel?> GetMediaByID(string _mediaID)
    {
        return await MediaDatabase.FindAsync(Guid.Parse(_mediaID));
    }

    /// <summary>
    /// Gets a media object by its ID
    /// </summary>
    /// <param name="_mediaID"></param>
    /// <returns></returns>
    public async Task<MediaModel?> GetMediaByID(Guid _mediaID)
    {
        return await MediaDatabase.FindAsync(_mediaID);
    }
    
    /// <summary>
    /// Gets a content object by its ID
    /// </summary>
    /// <param name="_contentID"></param>
    /// <returns></returns>
    public async Task<ContentUniversalModel?> GetContentByID(string _contentID)
    {
        return await ContentDatabase.FindAsync(_contentID);
    }
    
    /// <summary>
    /// Gets a template by its ID
    /// </summary>
    /// <param name="_templateID"></param>
    /// <returns></returns>
    public async Task<TemplateModel?> GetTemplateByID(string _templateID)
    {
        return await TemplateDatabase.FindAsync(Guid.Parse(_templateID));
    }

    /// <summary>
    /// Gets a template by its ID
    /// </summary>
    /// <param name="_templateID"></param>
    /// <returns></returns>
    public async Task<TemplateModel?> GetTemplateByID(Guid _templateID)
    {
        return await TemplateDatabase.FindAsync(_templateID);
    }

    /// <summary>
    /// Gets all the connected clients from the database
    /// </summary>
    /// <returns></returns>
    public async Task<List<ClientNodeModel?>> GetAllClients()
    {
        return await ClientNodesDatabase.ToListAsync();
    }
    
    /// <summary>
    /// Gets all the content IDs from the database along with their last update times
    /// </summary>
    /// <returns>A list of tuples containing content ID and last update time</returns>
    public async Task<List<(string Id, DateTime LastUpdated)>> GetAllContentIDs()
    {
        return await ContentDatabase.Select(_content => new ValueTuple<string, DateTime>(_content.Id.ToString(), _content.LastUpdated)).ToListAsync();
    }
    
    /// <summary>
    /// Gets all the template IDs from the database
    /// </summary>
    /// <returns></returns>
    public async Task<List<string>> GetAllTemplateIDs()
    {
        return await TemplateDatabase.Select(_template => _template.Id.ToString()).ToListAsync();
    }
    
    /// <summary>
    /// Gets all the templates from the database
    /// </summary>
    /// <returns></returns>
    public async Task<List<TemplateModel>> GetAllTemplates()
    {
        return await TemplateDatabase.ToListAsync();
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_templateID"></param>
    /// <returns></returns>
    public async Task<bool> DoesTemplateExist(Guid _templateID)
    {
        return await TemplateDatabase.AnyAsync(_template => _template.Id == _templateID);
    }
    
    /// <summary>
    /// Deletes an object from the database
    /// </summary>
    /// <param name="_objectID"></param>
    /// <returns></returns>
    public async Task DeleteObject(string _objectID)
    {
        // Delete the content object
        var _content = await GetContentByID(_objectID);
        if (_content != null)
        {
            // Check all templates and remove this content from their content lists
            var allTemplates = await TemplateDatabase.ToListAsync();
            foreach(var template in allTemplates)
            {
                if (template.TemplateContentList == null)
                {
                    Program.TriggerLog($"Template content list is null for template ({template.Id} | {template.TemplateName})", LogLevel.Error);
                    continue;
                }

                // Check if the content is in the template content list
                if(template.TemplateContentList.Contains(_objectID) == false)
                {
                    continue;
                }

                // Remove the content from the template content list
                template.TemplateContentList.Remove(_objectID);
                TemplateDatabase.Update(template);
                await SaveChangesAsync();
            }
            
            ContentDatabase.Remove(_content);
            await SaveChangesAsync();
        }

        // Validate if the ID is a valid GUID
        if (Guid.TryParse(_objectID, out _))
        {
            // Delete the template object
            var _template = await GetTemplateByID(_objectID);
            if (_template != null)
            {
                TemplateDatabase.Remove(_template);
                await SaveChangesAsync();
            }

            var _media = await GetMediaByID(_objectID);
            if (_media != null)
            {
                await MediaHandler.RemoveMediaData(_objectID);
                MediaDatabase.Remove(_media);
                await SaveChangesAsync();
            }
        }
    }

}