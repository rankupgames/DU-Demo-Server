using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.SignalR;

using Newtonsoft.Json;

using Project_DU_Main_Console.Database.Models;
using Project_DU_Main_Console.Features;

namespace Project_DU_Main_Console.Database.Controllers;

public static class ClientNodeController
{
    
    public static List<string> ConnectedMasterClients = new ();
    
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="_clientNodeString"></param>
    /// <returns></returns>
    public static async Task<ClientNodeModel?> AddClientNode(string _clientNodeString)
    {
        var _clientNodeObject = JsonConvert.DeserializeObject<ClientNodeModel>(_clientNodeString);
        if (_clientNodeObject == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return null;
        }

        // Check if the client node already exists
        await using var _database = new DatabaseContext();
        var existingNode = await _database.GetClientByID(_clientNodeObject.Id);
        if (existingNode != null)
        {
            // Update properties instead of tracking a new entity
            existingNode.IsOffline = false;
            existingNode.ConnectionID = _clientNodeObject.ConnectionID;
            existingNode.LastUpdated = DateTime.Now;
            _database.Update(existingNode);
            await _database.SaveChangesAsync();
            
            Program.TriggerLog($"Client Node with ID {_clientNodeObject.Id} already exists, updated status to online", LogLevel.Warning);
            return existingNode;
        }
        
        _clientNodeObject.IsOffline = false;
        await _database.ClientNodesDatabase.AddAsync(_clientNodeObject);
        await _database.SaveChangesAsync();
        
        Program.TriggerLog($"Added New Client Node {_clientNodeObject.DisplayName}");
        return _clientNodeObject;
    }
    
    /// <summary>
    /// Updates a client node by first verifying the node exists in the database
    /// </summary>
    /// <param name="_clientNodeString">JSON string of the client node to update</param>
    public static async Task UpdateClientNode(string _clientNodeString)
    {
        await using var _database = new DatabaseContext();
        var _clientNodeObject = JsonConvert.DeserializeObject<ClientNodeModel>(_clientNodeString);
        if (_clientNodeObject == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }
        
        // Verify the node exists in the database before updating
        var existingNode = await _database.GetClientByID(_clientNodeObject.Id);
        if (existingNode == null)
        {
            Program.TriggerLog($"Client Node with ID {_clientNodeObject.Id} not found", LogLevel.Error);
            return;
        }

        // Update the client node in the database
        _database.Update(_clientNodeObject);
        _clientNodeObject.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNodeObject.DisplayName}");
    }

    /// <summary>
    /// Update the client node
    /// </summary>
    /// <param name="_clientNodeModel"></param>
    /// <returns></returns>
    public static async Task UpdateClientNode(ClientNodeModel _clientNodeModel)
    {
        // Verify the node exists in the database before updating
        await using var _database = new DatabaseContext();
        var existingNode = await _database.GetClientByID(_clientNodeModel.Id);
        if (existingNode == null)
        {
            Program.TriggerLog($"Client Node with ID {_clientNodeModel.Id} not found", LogLevel.Error);
            return;
        }

        _database.Update(_clientNodeModel);
        _clientNodeModel.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNodeModel.DisplayName}");
    }

    /// <summary>
    /// Update the client node status
    /// </summary>
    /// <param name="_clientID"></param>
    /// <param name="_isOffline"></param>
    /// <returns></returns>
    public static async Task UpdateClientNodeStatusByID(string _clientID, bool _isOffline) {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.GetClientByID(_clientID);
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }

        _clientNode.IsOffline = _isOffline;
        _clientNode.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNode.DisplayName} status to {_isOffline}");
    }

    /// <summary>
    /// Update the client node status
    /// </summary>
    /// <param name="_clientID"></param>
    /// <param name="_isOffline"></param>
    /// <returns></returns>
    public static async Task UpdateClientNodeStatusByID(Guid _clientID, bool _isOffline) {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.GetClientByID(_clientID);
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }

        _clientNode.IsOffline = _isOffline;
        _clientNode.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNode.DisplayName} status to {_isOffline}");
    }

    /// <summary>
    /// Update the client node status by connection ID
    /// </summary>
    /// <param name="_connectionID">The connection ID of the client node</param>
    /// <param name="_isOffline">The offline status to set</param>
    /// <returns></returns>
    public static async Task UpdateClientNodeStatusByConnectionID(string _connectionID, bool _isOffline) {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.GetClientByConnectionID(_connectionID);
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }

        _clientNode.IsOffline = _isOffline;
        _clientNode.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNode.DisplayName} status to {_isOffline}");
    }

    /// <summary>
    /// Update the assigned client node template
    /// </summary>
    /// <param name="_clientUUID"></param>
    /// <param name="_templateID"></param>
    /// <returns></returns>
    public static async Task UpdateClientNodeTemplate(string _clientUUID, string _templateID)
    {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.GetClientByID(_clientUUID);
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }

        _clientNode.TemplateID = _templateID;
        _clientNode.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Updated Client Node {_clientNode.DisplayName} template to {_templateID}");
    }

    /// <summary>
    /// Update the client node screenshot
    /// </summary>
    /// <param name="_clientID"></param>
    /// <param name="_screenshotID"></param>
    /// <returns></returns>
    public static async Task UpdateClientNodeScreenshot(string _clientID, string _screenshotID)
    {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.GetClientByID(_clientID);
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }

        _clientNode.ScreenshotMediaID = _screenshotID;
        _clientNode.LastUpdated = DateTime.Now;
        await _database.SaveChangesAsync();
    }
    
    /// <summary>
    /// Remove the client node
    /// </summary>
    /// <param name="_clientID"></param>
    public static async Task RemoveClientNode(string _clientID)
    {
        await using var _database = new DatabaseContext();
        var _clientNode = await _database.ClientNodesDatabase.FirstOrDefaultAsync(_client => _client.Id == Guid.Parse(_clientID));
        if (_clientNode == null)
        {
            Program.TriggerLog($"Client Node Object is null", LogLevel.Error);
            return;
        }
        
        _database.Remove(_clientNode);
        await _database.SaveChangesAsync();
        Program.TriggerLog($"Removed Client Node {_clientNode.DisplayName}");
    }
    
    /// <summary>
    /// Get a client node by its ID
    /// </summary>
    /// <param name="_clientID"></param>
    /// <returns></returns>
    public static async Task<ClientNodeModel?> GetClientNodeById(string _clientID)
    {
        await using var _database = new DatabaseContext();
        return await _database.GetClientByID(_clientID);
    }

    /// <summary>
    /// Get a client node by its ID
    /// </summary>
    /// <param name="_clientID"></param>
    /// <returns></returns>
    public static async Task<ClientNodeModel?> GetClientNodeById(Guid _clientID)
    {
        await using var _database = new DatabaseContext();
        return await _database.GetClientByID(_clientID);
    }

    /// <summary>
    /// Get a client node by its connection ID
    /// </summary>
    /// <param name="_connectionID"></param>
    /// <returns></returns>
    public static async Task<ClientNodeModel?> GetClientNodeByConnectionID(string _connectionID)
    {
        await using var _database = new DatabaseContext();
        return await _database.GetClientByConnectionID(_connectionID);
    }

    /// <summary>
    /// Get all the connected nodes
    /// </summary>
    /// <returns></returns>
    public static async Task<List<ClientNodeModel>> GetAllConnectedNodes()
    {
        await using var _database = new DatabaseContext();        
        return await _database.GetAllClients();
    }

    


    #region Master Client Connection Methods


    /// <summary>
    /// Add a master client connection
    /// </summary>
    /// <param name="_masterClientConnectionID"></param>
    public static async Task AddMasterClientConnection(string _masterClientConnectionID)
    {
        if (ConnectedMasterClients.Contains(_masterClientConnectionID))
        {
            Program.TriggerLog($"Master Client Connection already exists: {_masterClientConnectionID}", LogLevel.Warning);
            return;
        } 
        
        ConnectedMasterClients.Add(_masterClientConnectionID);
    }
    
    /// <summary>
    /// Remove a master client connection
    /// </summary>
    /// <param name="_masterClientConnectionID"></param>
    public static async Task RemoveMasterClientConnection(string _masterClientConnectionID)
    {
        if (ConnectedMasterClients.Contains(_masterClientConnectionID) == false)
        {
            Program.TriggerLog($"Master Client Connection does not exist: {_masterClientConnectionID}", LogLevel.Warning);
            return;
        } 
        
        ConnectedMasterClients.Remove(_masterClientConnectionID);
    }
    
    /// <summary>
    /// Get all the master client connections
    /// </summary>
    /// <returns></returns>
    public static async Task<List<string>> GetMasterClientConnections()
    {
        return ConnectedMasterClients;
    }
    

    #endregion



}