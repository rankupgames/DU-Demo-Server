/*
 * Author: Miguel A. Lopez
 * Studio: Rank Up Games LLC
 */


using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

using Microsoft.Extensions.Logging;
using Project_DU_Main_Console.Database;
using Project_DU_Main_Console.Database.Models;
using Project_DU_Main_Console.Core;

namespace Project_DU_Main_Console.Core
{
    /// <summary>
    /// 
    /// </summary>
    [Serializable]
    public struct MediaHandler
    {

        /// <summary>
        /// 
        /// </summary>
        private static string mediaStorageDirectory;
        private static ConcurrentDictionary<string, string> mediaStorageCache = new();

        #region Generic Storage Methods


        /// <summary>
        /// if we have a storage cache manifest file, load it up. 
        /// </summary>
        public static void Initialize()
        {
            // create the media storage directory using StorageConfig
            mediaStorageDirectory = StorageConfig.MediaPath;
            
            // load up the cache 
            mediaStorageCache ??= new ConcurrentDictionary<string, string>();
        }

        /// <summary>
        /// Creates a file at the specified path if it doesn't exist
        /// </summary>
        private static string CreateFile(string _filePath)
        {
            if (File.Exists(_filePath) == false)
            {
                File.Create(_filePath).Dispose();
            }

            return _filePath;
        }

        /// <summary>
        /// Creates a directory at the specified path if it doesn't exist
        /// </summary>
        private static string CreateDirectory(string _directoryName)
        {
            var _baseDirectory = Path.Combine(StorageConfig.MediaPath, _directoryName);
            if (Directory.Exists(_baseDirectory))
            {
                return _baseDirectory;
            }

            Directory.CreateDirectory(_baseDirectory).Create();
            return _baseDirectory;
        }

        /// <summary>
        /// Creates a directory with a custom base path if it doesn't exist
        /// </summary>
        private static string CreateDirectory(string _newBaseDirectory, string _directoryName)
        {
            var _baseDirectory = Path.Combine(StorageConfig.MediaPath, _newBaseDirectory, _directoryName);
            if (Directory.Exists(_baseDirectory))
            {
                return _baseDirectory;
            }

            Directory.CreateDirectory(_baseDirectory).Create();
            return _baseDirectory;
        }
        
        
        #endregion



        #region Storage Methods
        
        /// <summary>
        /// Saves media data from a JSON string
        /// </summary>
        /// <param name="_mediaJson">JSON string containing media data</param>
        /// <param name="_overwrite">Whether to overwrite existing media</param>
        public static async Task SaveMediaData(string _mediaJson, bool _overwrite = false)
        {
            // Deserialize JSON to MediaModel
            if (string.IsNullOrWhiteSpace(_mediaJson))
            {
                Program.TriggerLog("Media JSON cannot be null or empty.", LogLevel.Error);
                return;
            }

            var _mediaModel = JsonConvert.DeserializeObject<MediaModel>(_mediaJson);
            if (_mediaModel == null)
            {
                Program.TriggerLog("Failed to deserialize media JSON.", LogLevel.Error);
                return;
            }

            await (_overwrite ? SaveMediaModelOverwrite(_mediaModel) : SaveMediaModel(_mediaModel));
        }

        /// <summary>
        /// Saves a MediaModel directly
        /// </summary>
        /// <param name="_mediaModel">The MediaModel to save</param>
        /// <param name="_overwrite">Whether to overwrite existing media</param>
        public static async Task SaveMediaData(MediaModel _mediaModel, bool _overwrite = false)
        {
            await (_overwrite ? SaveMediaModelOverwrite(_mediaModel) : SaveMediaModel(_mediaModel));
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="_mediaModel"></param>
        public static async Task SaveMediaModel(MediaModel _mediaModel)
        {
            var _extension = _mediaModel.mediaExtension.Equals("quicktime", StringComparison.OrdinalIgnoreCase) ? "mov" : _mediaModel.mediaExtension;
            var _filePath = Path.Combine(mediaStorageDirectory, $"{_mediaModel.Id}.{_extension}");
            if (string.IsNullOrWhiteSpace(_mediaModel.mediaData))
            {
                Program.TriggerLog("Media data is missing.", LogLevel.Error);
                return;
            }

            // Convert base64 to bytes (with fixed parsing)
            string base64Data = _mediaModel.mediaData.Contains(",") ? _mediaModel.mediaData.Split(",")[1] : _mediaModel.mediaData;
            var _byteData = Convert.FromBase64String(base64Data);
            
            // Compress the media
            _byteData = await MediaCompressor.CompressMedia(_byteData, _mediaModel.mediaType, $"{_mediaModel.Id}.{_extension}");
            await File.WriteAllBytesAsync(CreateFile(_filePath), _byteData);
            _mediaModel.mediaData = string.Empty; // Clear media data to avoid saving large base64 strings in DB
            
            // Check if media with this ID already exists in database
            await using var _database = new DatabaseContext();
            var existingMedia = await _database.GetMediaByID(_mediaModel.Id);
            if (existingMedia == null)
            {
                // Only add if it doesn't exist
                await _database.MediaDatabase.AddAsync(_mediaModel);
                Program.TriggerLog($"Added new media with ID {_mediaModel.Id}", LogLevel.Information);
            }
            else
            {
                // Update existing entry instead of adding a new one
                _database.Entry(existingMedia).CurrentValues.SetValues(_mediaModel);
                Program.TriggerLog($"Updated existing media with ID {_mediaModel.Id}", LogLevel.Information);
            }

            // save the changes to the database
            await _database.SaveChangesAsync();
            
            // add the media to the cache so we can quickly fetch the file
            mediaStorageCache.TryAdd(_mediaModel.Id.ToString(), _filePath);
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_mediaModel"></param>
        public static async Task SaveMediaModelOverwrite(MediaModel _mediaModel)
        {
            var _extension = _mediaModel.mediaExtension.Equals("quicktime", StringComparison.OrdinalIgnoreCase) ? "mov" : _mediaModel.mediaExtension;
            var _filePath = Path.Combine(mediaStorageDirectory, $"{_mediaModel.Id}.{_extension}");
            Console.WriteLine(_filePath);

            if (string.IsNullOrWhiteSpace(_mediaModel.mediaData))
            {
                Program.TriggerLog("Media data is missing.", LogLevel.Error);
                return;
            }

            // save the file on its own if we don't have a directory assigned
            string base64Data = _mediaModel.mediaData.Contains(",") ? _mediaModel.mediaData.Split(",")[1] : _mediaModel.mediaData;
            var _byteData = Convert.FromBase64String(base64Data);
            await File.WriteAllBytesAsync(CreateFile(_filePath), _byteData);
            _mediaModel.mediaData = string.Empty; // Clear media data to avoid saving large base64 strings in DB
            
            // add the media to the cache so we can quickly fetch the file
            mediaStorageCache.TryAdd(_mediaModel.Id.ToString(), _filePath);
        }
        
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_mediaID"></param>
        /// <returns></returns>
        public static async Task<string?> LoadMediaData(string _mediaID)
        {
            // after we grab the contents of the database.
            await using var _database = new DatabaseContext();
            var _mediaModal = await _database.GetMediaByID(_mediaID);
            if (_mediaModal == null)
            {
                Program.TriggerLog($"Media Model is currently null. {_mediaID}", LogLevel.Error);
                return null;
            }
            
            var _foundStoredMedia = mediaStorageCache.TryGetValue(_mediaID, out var _storedFilePath);
            var _filePath = _foundStoredMedia ? _storedFilePath : Path.Combine(mediaStorageDirectory, $"{_mediaID}.{_mediaModal.mediaExtension}"); 
            if (File.Exists(_filePath) == false)
            {
                Program.TriggerLog($"Stored media file ( {_mediaID} ) does not exist in current file path. {_filePath}", LogLevel.Error);
                return null;
            }

            if (_foundStoredMedia == false)
            {
                mediaStorageCache.TryAdd(_mediaID, _filePath);
            }
            
            // Load the media data from the file if it's not saved
            if (string.IsNullOrEmpty(_mediaModal.mediaData))
            {
                var _base64Data = Convert.ToBase64String(await File.ReadAllBytesAsync(_filePath));
                _mediaModal.mediaData = $"data:{_mediaModal.mediaType}/{_mediaModal.mediaExtension};base64,{_base64Data}";
            }
            
            return JsonConvert.SerializeObject(_mediaModal);
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_mediaID"></param>
        /// <returns></returns>
        public static async Task<MediaModel?> LoadMediaObject(string _mediaID)
        {
            var _mediaJson = await LoadMediaData(_mediaID);
            return string.IsNullOrWhiteSpace(_mediaJson) ? null : JsonConvert.DeserializeObject<MediaModel>(_mediaJson);
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_mediaID"></param>
        public static async Task RemoveMediaData(string _mediaID)
        {
            await using var _database = new DatabaseContext();
            var _mediaModal = await _database.GetMediaByID(_mediaID);
            if (_mediaModal == null)
            {
                return;
            }
            
            mediaStorageCache.TryGetValue(_mediaID, out var _filePath);
            if (File.Exists(_filePath) == false)
            {
                return;
            }
            
            File.Delete(_filePath);
            _database.MediaDatabase.Remove(_mediaModal);
        }
        
        
        #endregion
    }
}