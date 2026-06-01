/*
 * Author: Miguel A. Lopez
 * Studio: Rank Up Games LLC
 */

using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using Newtonsoft.Json;

using Project_DU_Main_Console.Core;
using Project_DU_Main_Console.Database;
using Project_DU_Main_Console.Database.Controllers;
using Project_DU_Main_Console.Database.Models;

namespace Project_DU_Main_Console.Features;

/// <summary>
/// Shared methods for all the hubs
/// </summary>
public class ServerHub : Hub
{
    protected readonly CancellationToken _cancellationToken = new ();

    

    #region Connection Methods
    
    /// <summary>
    /// Called when a client connects to the hub.
    /// Handles both regular clients and master clients.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        // Check if this is a master client connection (will be determined later in RegisterMaster)
        // For now, log as a regular client connection
        Program.TriggerLog($"Client connected: {Context.ConnectionId}");
        // await Clients.Caller.SendAsync("ConnectedConfirmation", Context.ConnectionId);
        await base.OnConnectedAsync();
    }
    
    /// <summary>
    /// Called when a client disconnects from the hub.
    /// Handles both regular clients and master clients.
    /// </summary>
    /// <param name="exception">The exception that caused the disconnect, if any</param>
    public override async Task OnDisconnectedAsync(Exception exception)
    {
        // Check if this was a master client
        var _clientNodeModel = await ClientNodeController.GetClientNodeByConnectionID(Context.ConnectionId);
        if (_clientNodeModel != null)
        {
            Program.TriggerLog($"Client disconnected: {Context.ConnectionId}", LogLevel.Error);
            await ClientNodeController.UpdateClientNodeStatusByConnectionID(Context.ConnectionId, true);
            await base.OnDisconnectedAsync(exception);
            await UpdatedClientNodeList();
            return;
        }

        Program.TriggerLog($"Master Client disconnected: {Context.ConnectionId}", LogLevel.Error);
        await ClientNodeController.RemoveMasterClientConnection(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    #endregion



    #region Master Client Methods
    
    /// <summary>
    /// Master server calls this method to register itself to the server
    /// </summary>
    public async Task RegisterMaster()
    {
        Program.TriggerLog($"Master Client Registered: {Context.ConnectionId}", LogLevel.Warning);
        
        // Trigger fill of the master client list and save the connection id
        await ClientNodeController.AddMasterClientConnection(Context.ConnectionId);
        await Clients.Client(Context.ConnectionId).SendAsync("ReceiveConfirmation", Program.GetServerDisplayName());
        await UpdatedClientNodeList(Context.ConnectionId);
        
        // Addon content to send to the master client
        await UpdateContent(Context.ConnectionId);
        await UpdateTemplate(Context.ConnectionId);
    }

    /// <summary>
    /// Updates the client node in the database
    /// </summary>
    /// <param name="clientNodeData"></param>
    public async Task UpdateClientNodeInDatabase(string clientNodeData)
    {
        Program.TriggerLog($"Client Node Database Updated: {clientNodeData}", LogLevel.Warning);
        var clientNodeModel = JsonConvert.DeserializeObject<ClientNodeModel>(clientNodeData);
        if (clientNodeModel == null)
        {
            Program.TriggerLog("Failed to deserialize client node JSON.", LogLevel.Error);
            return;
        }

        await using var database = new DatabaseContext();
        var existingClientNode = await database.ClientNodesDatabase.FirstOrDefaultAsync(c => c.Id == clientNodeModel.Id);
        if (existingClientNode == null)
        {
            Program.TriggerLog($"Client Node not found in database: {clientNodeModel.Id}", LogLevel.Error);
            await database.SaveChangesAsync(_cancellationToken);
            await UpdatedClientNodeList();
            return;
        }

        // Update properties individually instead of replacing the whole entity
        existingClientNode.DisplayName = clientNodeModel.DisplayName;
        existingClientNode.TemplateID = clientNodeModel.TemplateID;
        existingClientNode.LastUpdated = DateTime.Now;
        
        // No need to call Update() when modifying tracked entity
        await database.SaveChangesAsync(_cancellationToken);
        await UpdatedClientNodeList();

        try {
            // Check connection and notify client if needed
            var _clientNodeJson = JsonConvert.SerializeObject(clientNodeModel);
            await Clients.Client(clientNodeModel.ConnectionID).SendAsync("UpdateNodeProfileInClient", _clientNodeJson, _cancellationToken);
            Program.TriggerLog($"Updated Client Node {clientNodeModel.DisplayName} in database", LogLevel.Warning);
            
            // Check if the client node has a template ID
            if (string.IsNullOrEmpty(clientNodeModel.TemplateID)) {
                Program.TriggerLog($"Client Node {clientNodeModel.DisplayName} has no template ID", LogLevel.Error);
                return;
            }

            // Send the template to the client
            var templateModel = await database.GetTemplateByID(clientNodeModel.TemplateID);
            if (templateModel == null)
            {
                Program.TriggerLog($"Template not registered: {clientNodeModel.TemplateID}", LogLevel.Error);
                return;
            }

            var _templateJson = JsonConvert.SerializeObject(templateModel);
            await Clients.Client(clientNodeModel.ConnectionID).SendAsync("UpdateTemplateInClient", _templateJson, _cancellationToken);
            Program.TriggerLog($"Updated Template {clientNodeModel.TemplateID} in database", LogLevel.Warning);
        } catch (Exception _exception) {
            await ClientNodeController.UpdateClientNodeStatusByID(clientNodeModel.Id, true);
            Program.TriggerLog($"Error updating client node in database: {_exception.Message}", LogLevel.Error);
        }
    }
    
    /// <summary>
    /// Master server calls this method to remove a client node from the database
    /// </summary>
    /// <param name="clientID"></param>
    /// <returns></returns>
    public async Task RemoveClientNodeFromDatabase(string clientID)
    {
        Program.TriggerLog($"Master Client Requested Removal of Client Node: {clientID}", LogLevel.Warning);
        
        // Remove the client node from the database
        await ClientNodeController.RemoveClientNode(clientID);
        
        // Update the master client with the new client node list
        await UpdatedClientNodeList(Context.ConnectionId);
    }
    
    /// <summary>
    /// Master server calls this method to delete an object from the database
    /// </summary>
    /// <param name="objectID"></param>
    /// <returns></returns>
    public async Task DeleteObject(string objectID)
    {
        Program.TriggerLog($"Master Client Requested Deletion of Object: {objectID}", LogLevel.Warning);
        
        // Delete the object from the database
        await using var _database = new DatabaseContext();
        await _database.DeleteObject(objectID);
        
        // Update the master client with the new content
        await UpdateContent(Context.ConnectionId);
        await UpdateTemplate(Context.ConnectionId);
    }    
    
    #endregion


    
    #region Client -> Server Methods
    
    /// <summary>
    /// Client nodes call this method to register themselves to the server
    /// </summary>
    /// <param name="clientNode"></param>
    public async Task RegisterClientNode(string clientNode)
    {
        var _clientModel = await ClientNodeController.AddClientNode(clientNode);
        if (_clientModel == null)
        {
            Program.TriggerLog($"Client node not registered: {clientNode}", LogLevel.Error);
            return;
        }

        // Send confirmation of client node registration
        await Clients.Caller.SendAsync("UpdateNodeProfileInClient", clientNode);
        await UpdatedClientNodeList();
    }
    
    /// <summary>
    /// Client nodes call this method to request a template from the server
    /// </summary>
    /// <param name="templateID"></param>
    public async Task RequestTemplateFromServer(string templateID)
    {
        Program.TriggerLog("Client requesting template", LogLevel.Warning);

        // Check if the template is registered
        await using var _database = new DatabaseContext();
        var templateModel = await _database.GetTemplateByID(templateID);
        if (templateModel == null)
        {
            Program.TriggerLog($"Template not registered: {templateID}", LogLevel.Error);
            return;
        }

        // Send the template to the client
        await Clients.Caller.SendAsync("UpdateTemplateInClient", JsonConvert.SerializeObject(templateModel));
        Program.TriggerLog("Template sent to client", LogLevel.Warning);
    }

    /// <summary>
    /// Client nodes call this method to update their screenshot in the server
    /// </summary>
    /// <param name="clientID"></param>
    /// <param name="screenshotID"></param>
    /// <returns></returns>
    public async Task UpdateScreenshotInServer(string clientID, string screenshotID)
    {
        // Update the screenshot ID and save changes
        await ClientNodeController.UpdateClientNodeScreenshot(clientID, screenshotID);
        Program.TriggerLog($"Screenshot updated for client node: {clientID}", LogLevel.Warning);
    }

    #endregion



    #region Shared Client Methods
    
    
    /// <summary>
    /// Sends a list of all connected nodes to all master clients.
    /// Can be called by master.
    /// Is sent by the server when a new client connects/disconnects
    /// </summary>
    protected async Task UpdatedClientNodeList()
    {
        var _masterClientConnectedList = await ClientNodeController.GetMasterClientConnections();
        if (_masterClientConnectedList.Count == 0)
        {
            Program.TriggerLog("No Master Clients Connected", LogLevel.Error);
            return;
        }
        
        // if we do have something to send, send it to all master clients
        foreach (var _masterClient in _masterClientConnectedList)
        {
            await UpdatedClientNodeList(_masterClient);
        }

        // Update the client node in the database
        Program.TriggerLog("Updated Client Node List", LogLevel.Warning);
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_masterClientConnectionID"></param>
    protected async Task UpdatedClientNodeList(string _masterClientConnectionID)
    {
        var _nodeClientList = await ClientNodeController.GetAllConnectedNodes();
        if (_nodeClientList.Count == 0)
        {
            Program.TriggerLog("No Client Nodes Connected", LogLevel.Error);
        }
        
        await Clients.Client(_masterClientConnectionID).SendAsync("UpdatedClientNodeList", JsonConvert.SerializeObject(_nodeClientList), _cancellationToken);
    }
    
    /// <summary>
    /// 
    /// </summary>
    public async Task UpdateContent()
    {
        var _masterClientConnectedList = await ClientNodeController.GetMasterClientConnections();
        if (_masterClientConnectedList.Count == 0)
        {
            Program.TriggerLog("No Master Clients Connected", LogLevel.Error);
            return;
        }
        
        // if we do have something to send, send it to all master clients
        foreach (var _masterClient in _masterClientConnectedList)
        {
            await UpdateContent(_masterClient);
        }
    }
    
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_masterClientConnectionID"></param>
    protected async Task UpdateContent(string _masterClientConnectionID)
    {
        Program.TriggerLog($"Master Client {Context.ConnectionId} is requesting content ids", LogLevel.Warning);
        
        await using var _database = new DatabaseContext();
        var _contentList = await _database.GetAllContentIDs();
        if (_contentList.Count == 0)
        {
            Program.TriggerLog("No Content Found", LogLevel.Error);
            return;
        }
        
        await Clients.Client(_masterClientConnectionID).SendAsync("UpdateContentData", JsonConvert.SerializeObject(_contentList), _cancellationToken);
    }
    
    /// <summary>
    /// 
    /// </summary>
    public async Task UpdateTemplate()
    {
        var _masterClientConnectedList = await ClientNodeController.GetMasterClientConnections();
        if (_masterClientConnectedList.Count == 0)
        {
            Program.TriggerLog("No Master Clients Connected", LogLevel.Error);
            return;
        }
        
        // if we do have something to send, send it to all master clients
        foreach (var _masterClient in _masterClientConnectedList)
        {
            await UpdateTemplate(_masterClient);
        }
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_masterClientConnectionID"></param>
    protected async Task UpdateTemplate(string _masterClientConnectionID)
    {
        Program.TriggerLog($"Master Client {Context.ConnectionId} is requesting templates ids", LogLevel.Warning);
        
        await using var _database = new DatabaseContext();
        var _templateList = await _database.GetAllTemplates();
        if (_templateList.Count == 0)
        {
            Program.TriggerLog("No Templates Found", LogLevel.Error);
            return;
        }
        
        await Clients.Client(_masterClientConnectionID).SendAsync("UpdateTemplateData", JsonConvert.SerializeObject(_templateList), _cancellationToken);
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_templateData"></param>
    public async Task UpdateTemplateInDatabase(string _templateData)
    {
        Program.TriggerLog($"Template Database Updated: {_templateData}", LogLevel.Warning);
        var _templateModel = JsonConvert.DeserializeObject<TemplateModel>(_templateData);
        if (_templateModel == null)
        {
            Program.TriggerLog("Failed to deserialize template JSON.", LogLevel.Error);
            return;
        }
            
        // Check if the template already exists
        await using var _database = new DatabaseContext();
        if (await _database.DoesTemplateExist(_templateModel.Id))
        {
            // update the template to the database
            _templateModel.LastUpdated = DateTime.Now;
            _database.TemplateDatabase.Update(_templateModel);
            await _database.SaveChangesAsync(_cancellationToken);
            return;
        }
        
        // add the template to the database
        _templateModel.TimeCreated = DateTime.Now;
        _templateModel.LastUpdated = DateTime.Now;
        await _database.TemplateDatabase.AddAsync(_templateModel, _cancellationToken);
        await _database.SaveChangesAsync(_cancellationToken);
        
        // Trigger a template update to all master clients that are currently connected as we've added new content
        await UpdateTemplate();
    }
    
    #endregion
    
    
    
    #region Media/Storage Content Streaming (goes both ways, client/master -> server, server -> client/master)
    
    /// <summary>
    /// Client nodes send media to be cached on the server
    /// </summary>
    /// <param name="stream"></param>
    public async Task UploadMediaToStorageStream(IAsyncEnumerable<string> stream)
    {
        var mediaJson = string.Empty;
        Program.TriggerLog("Started Streaming Media to server", LogLevel.Warning);
        await foreach (var item in stream.WithCancellation(_cancellationToken))
        {
            mediaJson += item;
        }

        await MediaHandler.SaveMediaData(mediaJson);
        Program.TriggerLog("Finished Streaming Media to server", LogLevel.Warning);
    }

    /// <summary>
    /// Master client sends media to be cached on the server
    /// </summary>
    /// <param name="stream"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async IAsyncEnumerable<string> DownloadMediaFromStorageStream(string _mediaId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_mediaId))
        {
            Program.TriggerLog("Media ID is null or empty", LogLevel.Error);
            yield return ""; // Return empty string if media ID is invalid
            yield break;
        }

        var mediaContent = await MediaHandler.LoadMediaObject(_mediaId);
        if (mediaContent == null)
        {
            Program.TriggerLog("Failed to load media from storage", LogLevel.Error);
            yield return ""; // Return empty string if media not found
            yield break;
        }

        // Break the media content into chunks and send it to the requesting client
        Program.TriggerLog("Starting client data stream", LogLevel.Warning);
        foreach (var chunk in ChunkData(JsonConvert.SerializeObject(mediaContent), 16384)) // Break the media content into chunks
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return chunk;
        }
        
        Program.TriggerLog("Finished client data stream");
    }

    /// <summary>
    /// Master client sends media to be cached on the server
    /// </summary>
    /// <param name="stream"></param>
    public async Task UploadToStorageStream(IAsyncEnumerable<string> stream)
    {
        var contentMetaJson = string.Empty;
        Program.TriggerLog("Started Streaming Media to server", LogLevel.Warning);
        await foreach (var item in stream.WithCancellation(_cancellationToken))
        {
            contentMetaJson += item;
        }
        
        var _contentMetaObject = JsonConvert.DeserializeObject<ContentMeta>(contentMetaJson); 
        if (_contentMetaObject == null)
        {
            Program.TriggerLog("Failed to deserialize media JSON.", LogLevel.Error);
            return;
        }

        _contentMetaObject.TimeCreated = DateTime.Now;
        _contentMetaObject.LastUpdated = DateTime.Now;

        await using var _database = new DatabaseContext();
        var _contentType = Enum.Parse<ContentType>(_contentMetaObject._contentType);
        switch (_contentType)
        {
            case ContentType.Profile:
            {
                // Check if content already exists
                var existingContent = await _database.ContentDatabase.FirstOrDefaultAsync(c => c.Id == _contentMetaObject.Id);
                if (existingContent == null)
                {
                    // create a new universal content model
                    var _contentUniversal = new ContentUniversalModel
                    {
                        Id = _contentMetaObject.Id, 
                        TimeCreated = _contentMetaObject.TimeCreated,
                        LastUpdated = _contentMetaObject.LastUpdated,
                        contentName = _contentMetaObject._contentName,
                        contentType = _contentType, 
                        contentJson = JsonConvert.SerializeObject(_contentMetaObject._contentProfileObject),
                    };

                    // save the changes to the database
                    await _database.ContentDatabase.AddAsync(_contentUniversal, _cancellationToken);
                    
                    // save the changes to the database
                    await _database.SaveChangesAsync(_cancellationToken);
                    break;
                }
                
                // update the content if it already exists
                existingContent.LastUpdated = _contentMetaObject.LastUpdated;
                existingContent.contentName = _contentMetaObject._contentName;
                existingContent.contentJson = JsonConvert.SerializeObject(_contentMetaObject._contentProfileObject);
                _database.ContentDatabase.Update(existingContent);

                // save the changes to the database
                await _database.SaveChangesAsync(_cancellationToken);
            } break;
            
            
            case ContentType.Media:
            {
                // Check if content exists first
                var existingContent = await _database.ContentDatabase.FirstOrDefaultAsync(c => c.Id == _contentMetaObject.Id);
                if (existingContent == null)
                {
                    // Create new content with media
                    var _contentUniversal = new ContentUniversalModel
                    {
                        Id = _contentMetaObject.Id,
                        TimeCreated = _contentMetaObject.TimeCreated,
                        LastUpdated = _contentMetaObject.LastUpdated,
                        contentName = _contentMetaObject._contentName,
                        contentType = _contentType,
                        contentJson = JsonConvert.SerializeObject(_contentMetaObject._contentMediaObject),
                    };
                    await _database.ContentDatabase.AddAsync(_contentUniversal, _cancellationToken);
                    
                    // Save new media only for new content
                    await MediaHandler.SaveMediaModel(_contentMetaObject._mediaObject);

                    // save the changes to the database
                    await _database.SaveChangesAsync(_cancellationToken);
                    break;
                }

                // Update only metadata, preserve existing media content
                var existingMediaObject = JsonConvert.DeserializeObject<ContentMediaModel>(existingContent.contentJson);
                _contentMetaObject._contentMediaObject.contentMediaID = existingMediaObject.contentMediaID;
                
                existingContent.contentName = _contentMetaObject._contentName;   
                existingContent.contentJson = JsonConvert.SerializeObject(_contentMetaObject._contentMediaObject);
                existingContent.LastUpdated = _contentMetaObject.LastUpdated;
                _database.ContentDatabase.Update(existingContent);

                // save the changes to the database
                await _database.SaveChangesAsync(_cancellationToken);
            } break;
            
            default:
                Program.TriggerLog("Unknown Content Type", LogLevel.Error);
                break;
        }
        
        // Trigger updates to all master clients
        await UpdateContent();
        await UpdateTemplate();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="_contentId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async IAsyncEnumerable<string> DownloadFromStorageStream(string _contentId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            Program.TriggerLog("Cancelled Download from storage", LogLevel.Error);
            yield break;
        }

        if (string.IsNullOrEmpty(_contentId))
        {
            Program.TriggerLog("Content ID is empty", LogLevel.Error);
            yield break;
        }
        
        // fetch the content from the database
        await using var _database = new DatabaseContext();
        var _contentUniversal = await _database.GetContentByID(_contentId);
        
        // if the content is not found, log an error and return
        if (_contentUniversal == null)
        {
            Program.TriggerLog($"Content not found in database {_contentId}", LogLevel.Error);
            yield break;
        }
        
        // deserialize the content and send it to the master client
        var _downloadContent = string.Empty;
        var _contentMeta = new ContentMeta();
        switch (_contentUniversal.contentType)
        {
            case ContentType.Profile:
            {
                _contentMeta.Id = _contentUniversal.Id;
                _contentMeta.TimeCreated = _contentUniversal.TimeCreated;
                _contentMeta.LastUpdated = _contentUniversal.LastUpdated;
                _contentMeta._contentName = _contentUniversal.contentName;
                _contentMeta._contentType = _contentUniversal.contentType.ToString();
                _contentMeta._contentProfileObject = JsonConvert.DeserializeObject<ContentProfileModel>(_contentUniversal.contentJson);
                _downloadContent = JsonConvert.SerializeObject(_contentMeta);
            } break;
            
            case ContentType.Media:
            {
                _contentMeta.Id = _contentUniversal.Id;
                _contentMeta.TimeCreated = _contentUniversal.TimeCreated;
                _contentMeta.LastUpdated = _contentUniversal.LastUpdated;
                _contentMeta._contentName = _contentUniversal.contentName;
                _contentMeta._contentType = _contentUniversal.contentType.ToString();
                _contentMeta._contentMediaObject = JsonConvert.DeserializeObject<ContentMediaModel>(_contentUniversal.contentJson);
                if (_contentMeta._contentMediaObject == null)
                {
                    Program.TriggerLog("Failed to deserialize media JSON.", LogLevel.Error);
                    yield break;
                }

                var _mediaID = _contentMeta._contentMediaObject.contentMediaID;
                if (string.IsNullOrEmpty(_mediaID))
                {
                    Program.TriggerLog("Media ID is empty", LogLevel.Error);
                    yield break;
                }
                
                var _mediaContent = await MediaHandler.LoadMediaObject(_mediaID); // Retrieve the media content by ID
                if (_mediaContent == null)
                {
                    // If the media content is empty, log an error
                    Program.TriggerLog($"Couldn't find Stored Content ({_mediaID})", LogLevel.Error);
                    yield break;
                }
                
                // Add the media content to the content meta
                _contentMeta._mediaObject = _mediaContent;
                _downloadContent = JsonConvert.SerializeObject(_contentMeta);
            } break;
            
            default:
            {
                Program.TriggerLog("Unknown Content Type", LogLevel.Error);
            } break;
        }
        
        // Break the media content into chunks and send it to the requesting client
        Program.TriggerLog("Starting client data stream", LogLevel.Warning);
        foreach (var chunk in ChunkData(_downloadContent, 16384)) // Break the media content into chunks
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return chunk;
        }
        
        Program.TriggerLog("Finished client data stream");
    }

    /// <summary>
    /// Creates a chunk for the data
    /// </summary>
    /// <param name="str"></param>
    /// <param name="chunkSize"></param>
    /// <returns></returns>
    private static IEnumerable<string> ChunkData(string str, int chunkSize)
    {
        for (var _index = 0; _index < str.Length; _index += chunkSize)
        {
            if (_index + chunkSize > str.Length) chunkSize = str.Length - _index;
            yield return str.Substring(_index, chunkSize);
        }
    }


    #endregion

    /// <summary>
    /// Checks if the connection is alive
    /// </summary>
    public async Task PingCheck()
    {
        Program.TriggerLog("Ping Check", LogLevel.Warning);
    }
}