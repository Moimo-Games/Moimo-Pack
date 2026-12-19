#if SUPABASE

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moimo.Core;
using Moimo.Modules;
using Moimo.Utility;
using Newtonsoft.Json;
using UnityEngine;
using Supabase;

namespace Moimo.Cloud
{
    public class SUPABASE : GlobalBehaviour
    {
        public static Client Client { get; private set; }

        public static bool IsEnabled
        {
            get
            {
                var _pack = SO.Get<PackSetting>();
                return _pack != null && _pack.isSupabase;
            }
        }

        private static bool _cloudDirty;
        private static CancellationTokenSource _cloudCts;
        private static int _cloudSaveVersion;
        private static readonly SemaphoreSlim CloudUpsertGate = new(1, 1);

        public static void MarkDirty()
        {
            if (!IsEnabled)
                return;

            _cloudDirty = true;
        }

        public static void ClearDirty()
        {
            _cloudDirty = false;
        }

        public static void SaveCloud()
        {
            if (!IsEnabled)
                return;

            var _json = STORAGE.GetJson();
            var _version = Interlocked.Increment(ref _cloudSaveVersion);

            var _cts = new CancellationTokenSource();
            var _old = Interlocked.Exchange(ref _cloudCts, _cts);
            try
            {
                _old?.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                _old?.Dispose();
            }

            _ = SaveCloudSafe(_version, _json, _cts.Token);
        }

        public static void SaveCloudIfDirty()
        {
            if (!_cloudDirty)
                return;

            SaveCloud();
        }

        private static bool IsCurrent(int version, CancellationToken token)
        {
            return !token.IsCancellationRequested && version == Volatile.Read(ref _cloudSaveVersion);
        }

        private static async Task SaveCloudSafe(int version, string gameData, CancellationToken token)
        {
            try
            {
                if (!IsCurrent(version, token))
                    return;

                if (Client == null)
                {
                    if (IsCurrent(version, token))
                        Debug.LogWarning("[Supabase] Cloud save skipped: client is not initialized.");
                    return;
                }

                if (!await NETWORK.IsConnection())
                {
                    if (IsCurrent(version, token))
                        Debug.LogWarning("[Supabase] Cloud save skipped: no internet connection.");
                    return;
                }

                if (!IsCurrent(version, token))
                    return;

                var _user = Client.Auth.CurrentUser;
                if (_user == null)
                {
                    if (IsCurrent(version, token))
                        Debug.LogWarning("[Supabase] Cloud save skipped: user is not authenticated.");
                    return;
                }

                await CloudUpsertGate.WaitAsync(token);

                try
                {
                    if (!IsCurrent(version, token))
                        return;

                    Debug.Log("[Supabase] Saving game data...");

                    await Client
                        .From<GameDatabase>()
                        .Upsert(new GameDatabase
                        {
                            Id = _user.Id,
                            GameData = gameData
                        });

                    if (!IsCurrent(version, token))
                        return;

                    _cloudDirty = false;
                    Debug.Log("[Supabase] Game data saved successfully.");
                }
                finally
                {
                    CloudUpsertGate.Release();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception _e)
            {
                if (IsCurrent(version, token))
                    Debug.LogWarning($"[Supabase] Cloud save skipped: {_e.Message}");
            }
        }

        public override async Task InitializeAsync()
        {
            if (!IsEnabled)
            {
                Client = null;
                Debug.Log("[Supabase] Disabled (isSupabase = false).");
                return;
            }

            try
            {
                var _result = await Setup().WithTimeout(5);
                if (!_result.IsSuccess)
                    Debug.LogError($"[Supabase] Setup failed: {_result.Error}");
            }
            catch (Exception _e)
            {
                Client = null;
                Debug.LogError($"[Supabase] Initialization timed out or failed: {_e.Message}");
            }
        }

        private async Task<NetworkResult> Setup()
        {
            try
            {
                Debug.Log("[Supabase] Initializing...");

                var _pack = SO.Get<PackSetting>();
                if (_pack == null || !_pack.isSupabase)
                    return new NetworkResult("Supabase is disabled.");

                var _setting = _pack.supabase;

                if (_setting == null)
                    return new NetworkResult("Supabase settings are null.");

                Client = new Client(
                    _setting.url,
                    _setting.key,
                    new SupabaseOptions
                    {
                        AutoRefreshToken = true,
                        AutoConnectRealtime = false,
                        SessionHandler = new UnitySessionHandler()
                    }
                );

                await Client.InitializeAsync();

                var _session = Client.Auth.CurrentSession;
                var _user = Client.Auth.CurrentUser;

                if (_session != null && _user != null)
                {
                    Debug.Log($"[Supabase] Existing session found. User: {_user.Id}");
                }
                else
                {
                    Debug.Log("[Supabase] No existing session found.");
                }

                Debug.Log("[Supabase] Initialization completed.");

                return new NetworkResult();
            }
            catch (Exception _e)
            {
                Client = null;

                Debug.LogError($"[Supabase] Initialization failed: {_e}");

                return new NetworkResult($"Supabase initialization failed: {_e.Message}");
            }
        }

        public static async Task<NetworkResult<GameDatabase>> GetData()
        {
            Debug.Log("[Supabase] get game data...");

            if (!IsEnabled)
                return new NetworkResult<GameDatabase>("Supabase is disabled.");

            if (Client == null)
                return new NetworkResult<GameDatabase>("Supabase client is not initialized.");

            if (!await NETWORK.IsConnection())
                return new NetworkResult<GameDatabase>("No internet connection.");

            try
            {
                var _user = Client.Auth.CurrentUser;

                if (_user == null)
                    return new NetworkResult<GameDatabase>("User is not authenticated.");

                var _response =
                    await Client
                        .From<GameDatabase>()
                        .Where(x => x.Id == _user.Id)
                        .Get();

                if (_response.Models == null ||
                    _response.Models.Count == 0)
                {
                    return new NetworkResult<GameDatabase>("Game data not found.");
                }

                var _model = _response.Models[0];
                if (_model == null || string.IsNullOrEmpty(_model.GameData))
                {
                    return new NetworkResult<GameDatabase>("Game data not found.");
                }

                Debug.Log("[Supabase] Game data get successfully.");

                return new NetworkResult<GameDatabase>(_model);
            }
            catch (Exception _e)
            {
                Debug.LogError($"[Supabase] Failed to fetch game data: {_e}");

                return new NetworkResult<GameDatabase>(
                    _e.Message
                );
            }
        }

        public static async Task<NetworkResult> SaveData()
        {
            return await SaveData(STORAGE.GetJson());
        }

        public static async Task<NetworkResult> SaveData(
            string gameData)
        {
            Debug.Log("[Supabase] Saving game data...");

            if (!IsEnabled)
                return new NetworkResult("Supabase is disabled.");

            if (Client == null)
                return new NetworkResult("Supabase client is not initialized.");

            if (!await NETWORK.IsConnection())
                return new NetworkResult("No internet connection.");

            try
            {
                var _user = Client.Auth.CurrentUser;

                if (_user == null)
                    return new NetworkResult("User is not authenticated.");

                await Client
                    .From<GameDatabase>()
                    .Upsert(new GameDatabase
                    {
                        Id = _user.Id,
                        GameData = gameData
                    });

                Debug.Log("[Supabase] Game data saved successfully.");

                return new NetworkResult();
            }
            catch (Exception _e)
            {
                Debug.LogError($"[Supabase] Failed to save game data: {_e}");

                return new NetworkResult(
                    _e.Message
                );
            }
        }

        public static async Task<NetworkResult<DateTime>> GetTime()
        {
            Debug.Log("[Supabase] Fetching server time...");

            if (!IsEnabled)
                return new NetworkResult<DateTime>("Supabase is disabled.");

            if (Client == null)
                return new NetworkResult<DateTime>("Supabase client is not initialized.");

            if (!await NETWORK.IsConnection())
                return new NetworkResult<DateTime>("No internet connection.");

            try
            {
                var _response =
                    await Client
                        .Rpc(
                            "get_server_time",
                            new Dictionary<string, object>()
                        )
                        .WithTimeout(5f);

                var _serverTime =
                    DateTime.Parse(_response.Content)
                        .ToUniversalTime();

                Debug.Log($"[Supabase] Server time received: {_serverTime:O}");

                return new NetworkResult<DateTime>(_serverTime);
            }
            catch (Exception _e)
            {
                Debug.LogError($"[Supabase] Failed to fetch server time: {_e}");

                return new NetworkResult<DateTime>($"Failed to fetch server time: {_e.Message}");
            }
        }

        public static async Task<NetworkResult<List<T>>> GetFunction<T>(string functionName)
        {
            if (!IsEnabled)
                return new NetworkResult<List<T>>("Supabase is disabled.");

            if (Client == null)
                return new NetworkResult<List<T>>("Supabase client is not initialized.");

            if (!await NETWORK.IsConnection())
                return new NetworkResult<List<T>>("No internet connection.");

            try
            {
                var _response = await Client.Rpc(
                    functionName,
                    new Dictionary<string, object>()
                );

                if (string.IsNullOrEmpty(_response.Content))
                    return new NetworkResult<List<T>>("Empty response.");

                var _list = JsonConvert.DeserializeObject<List<T>>(_response.Content);
                if (_list == null)
                    return new NetworkResult<List<T>>("Failed to parse response.");

                return new NetworkResult<List<T>>(_list);
            }
            catch (Exception _e)
            {
                Debug.LogError($"[Supabase] GetFunction {functionName} failed: {_e.Message}");
                return new NetworkResult<List<T>>(_e.Message);
            }
        }

        public static string GetPlayerNameAuth()
        {
            var _user = Client?.Auth?.CurrentUser;
            if (_user == null)
                return "Unknown";

            if (_user.UserMetadata != null && _user.UserMetadata.ContainsKey("full_name"))
                return _user.UserMetadata["full_name"]?.ToString() ?? _user.Email ?? "Unknown";

            return _user.Email ?? "Unknown";
        }

        public static (string id, string authName) GetCurrentUser()
        {
            var _user = Client?.Auth?.CurrentUser;
            if (_user == null)
                return (null, null);

            var _authName = "Unknown";
            if (_user.UserMetadata != null && _user.UserMetadata.ContainsKey("full_name"))
                _authName = _user.UserMetadata["full_name"]?.ToString() ?? _user.Email ?? "Unknown";
            else
                _authName = _user.Email ?? "Unknown";

            return (_user.Id, _authName);
        }
    }
}

#endif