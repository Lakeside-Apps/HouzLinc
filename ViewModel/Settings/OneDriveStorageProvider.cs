/* Copyright 2022 Christian Fortini

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using Common;
using Insteon.Serialization.Houselinc;
using Insteon.Model;
using System.Diagnostics;


namespace ViewModel.Settings;
internal class OneDriveStorageProvider : StorageProvider
{
    internal const string Name = "OneDrive";
    internal override string ProviderName => Name;

#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously
    internal override async Task<object?> PickExistingStorage()
#pragma warning restore CS1998 // Async method lacks 'await' operators and will run synchronously
    {
        return null;
    }

#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously
    internal override async Task<object?> PickNewStorage()
#pragma warning restore CS1998 // Async method lacks 'await' operators and will run synchronously
    {
        return null;
    }

    internal override string GetStoragePath(object? storage)
    {
        return $"OneDrive/{HouseFilePathOnOneDrive}";
    }

#if DEBUG
    // For testing, see base class
    internal override bool TrySimulateUnreachable(bool unreachable)
    {
        OneDrive.SimulateUnreachable = unreachable;
        return true;
    }

    internal override bool IsSimulatingUnreachable => OneDrive.SimulateUnreachable;
#endif

    internal override async Task<House?> LoadFromStorage(object? storage, bool isNew)
    {
        if (!await TryConnectToOneDriveAsync())
        {
            return null;
        }
        else if (!await HouseFileExistsOnOneDrive())
        {
            // Create new house configuration
            var house = new House().EnsureNew();
            return (await SaveToStorage(storage, house)) ? house : null;
        }
        else
        {
            return await LoadHouseFromOneDrive();
        }
    }

    internal override async Task<bool> SaveToStorage(object? storage, House house)
    {
        return await MergeAndSaveHouseToOneDrive(house);
    }

    // Name of the file used to save the house configuration (model)
    private const string HouseFileName = "houselinc.xml";

    // House configuration (model) file path on OneDrive
    private static string HouseFilePathOnOneDrive => OneDrive.Instance.GetAppRootItemPath(HouseFileName);

    // Attempt to connect to OneDrive
    private static async Task<bool> TryConnectToOneDriveAsync()
    {
        return await OneDrive.Instance.ConnectAsync();
    }

    // Check if given file exist on OneDrive
    private static async Task<bool> HouseFileExistsOnOneDrive()
    {
        return await OneDrive.Instance.GetItemFromAppRootAsync(HouseFileName) != null;
    }

    /// Loads the House configuration (model) from a preset file in the App root of OneDrive
    /// Only houselinc.xml like format supported at this time
    private static async Task<House?> LoadHouseFromOneDrive()
    {
        using (var stream = await OneDrive.Instance.ReadFileFromAppRootAsync(HouseFileName))
        {
            if (stream != null)
            {
                var house = await HLSerializer.Deserialize(stream);
                if (house != null)
                {
                    // If serialization indicated that we have to round trip immediatly back to storage
                    // (e.g., to persist back a model format change), handle it
                    if (house.RequestSaveAfterLoad && !await SaveHouseToOneDrive(house))
                        return null;

                    Logger.Log.Debug("Model Loaded");
                    return house;
                }
            }
        }

        return null;
    }

    // Saves the house configuration (model) to a file in the App root of OneDrive
    public static async Task<bool> SaveHouseToOneDrive(House house)
    {
        using (var stream = new MemoryStream())
        {
            if (await HLSerializer.Serialize(stream, house))
            {
                if (await OneDrive.Instance.SaveFileToAppRootAsync(HouseFileName, stream))
                {
                    Logger.Log.Debug("Model saved");
                    return true;
                }
            }
        }
        return false;
    }

    // <summary>
    // To allow multiple instances of the app to work concurrently on the same model file.
    // Merge in outside changes and then saves the model to a file in the App root of OneDrive.
    // Only houselinc.xml like format supported at this time
    // </summary>
    // <returns>success</returns>
    public static async Task<bool> MergeAndSaveHouseToOneDrive(House house)
    {
        bool success = false;
        using (var stream = await OneDrive.Instance.ReadFileFromAppRootAsync(HouseFileName))
        {
            if (stream != null)
            {
                // First load the house model from storage,
                // potentially last saved by another instance of this app
                House? lastSavedHouse = await HLSerializer.Deserialize(stream);
                if (lastSavedHouse != null)
                {
                    // Merge in our local changes since we last saved the model
                    house.PlayChanges(lastSavedHouse);

                    // The result is a new model that is a merge of the last saved model and our local changes
                    // We copy it back to our working house model, allowing UI notificaitons for what may have changed
                    house.CopyFrom(lastSavedHouse);

#if DEBUG
                    // TEMPORARY: Check that the merge worked
                    // (assumes the file was not modified by another instance of the app)
                    Debug.Assert(house.IsIdenticalTo(lastSavedHouse));
#endif
                    success = true;
                }
            }
        }

        return success ? await SaveHouseToOneDrive(house) : false;
    }
}
