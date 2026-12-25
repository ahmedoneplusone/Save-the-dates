using System;
using System.Text;
using Alhaq.Core;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// The save in Play Games saved games (Android). This assembly only builds with the Google Play Games plugin for Unity
    /// in the project and ALHAQ_PGS in the Android scripting defines, which go in once the game has a Play Console entry with
    /// Play Games Services and Saved Games switched on (its Android Setup run with the app id). Until then CloudSync has no
    /// Android store and the game saves on the phone only, as before.
    ///
    /// One snapshot, CloudSave.Key. Play Games' own conflicts (two phones committing at once) keep the copy with the longer
    /// play time; CloudSave then merges that copy into the phone's save, so progress from both is kept.
    /// </summary>
    sealed class PlayGamesStore : ICloudStore
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => CloudSync.AndroidFactory = () => new PlayGamesStore();

        static readonly DateTime Started = DateTime.UtcNow;
        TimeSpan _played;

        static ISavedGameClient Client => PlayGamesPlatform.Instance.SavedGame;

        public void Start(string listener, Action<bool> ready)
        {
            PlayGamesPlatform.Activate();
            // Play Games signs the player in by itself when it can; a player who declined just plays without the cloud
            PlayGamesPlatform.Instance.Authenticate(status => ready(status == SignInStatus.Success));
        }

        public void Load(Action<string> done)
        {
            Open((status, meta) =>
            {
                if (status != SavedGameRequestStatus.Success) { done(null); return; }
                _played = meta.TotalTimePlayed;
                Client.ReadBinaryData(meta, (readStatus, data) =>
                    done(readStatus == SavedGameRequestStatus.Success && data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : null));
            });
        }

        public void Save(string json)
        {
            Open((status, meta) =>
            {
                if (status != SavedGameRequestStatus.Success) return;
                var played = _played + (DateTime.UtcNow - Started);
                var update = new SavedGameMetadataUpdate.Builder()
                    .WithUpdatedDescription("الحق التمر")
                    .WithUpdatedPlayedTime(played)
                    .Build();
                Client.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(json), (s, m) => { });
            });
        }

        static void Open(Action<SavedGameRequestStatus, ISavedGameMetadata> done) =>
            Client.OpenWithAutomaticConflictResolution(CloudSave.Key, DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime, done);
    }
}
