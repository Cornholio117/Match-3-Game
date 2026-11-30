using System;
using UnityEngine;

namespace Game.Runtime.Save
{
    /// <summary>
    /// The shape of the save file for Unity's JSON tool. JsonUtility reads serialized fields, and the field names become
    /// the JSON names, so renaming one is a change of file format and needs a new save version.
    /// </summary>
    [Serializable]
    public sealed class SaveDataDto
    {
        [SerializeField] private int _version;
        [SerializeField] private int[] _levelStars;

        public int Version => _version;
        public int[] LevelStars => _levelStars;

        public SaveDataDto(int version, int[] levelStars)
        {
            _version = version;
            _levelStars = levelStars;
        }
    }
}
