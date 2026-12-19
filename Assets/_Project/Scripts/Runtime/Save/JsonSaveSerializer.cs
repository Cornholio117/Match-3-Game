using System;
using Game.Core.Save;
using UnityEngine;

namespace Game.Runtime.Save
{
    /// <summary>Reads and writes the save file with Unity's JsonUtility. It never throws on bad text.</summary>
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        public string ToJson(SaveSnapshot snapshot)
        {
            return JsonUtility.ToJson(new SaveDataDto(snapshot.Version, snapshot.LevelStars, snapshot.Coins, snapshot.Hammers, snapshot.DeliveredPurchases));
        }

        public bool TryFromJson(string json, out SaveSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrEmpty(json))
                return false;

            SaveDataDto dto;
            try
            {
                dto = JsonUtility.FromJson<SaveDataDto>(json);
            }
            catch (ArgumentException)
            {
                // JsonUtility throws ArgumentException for text that is not a JSON object.
                return false;
            }

            // JSON that is valid but lacks the star list (for example "{}") is not a usable save either.
            if (dto == null || dto.LevelStars == null)
                return false;

            snapshot = new SaveSnapshot(dto.Version, dto.LevelStars, dto.Coins, dto.Hammers, dto.DeliveredPurchases);
            return true;
        }
    }
}
