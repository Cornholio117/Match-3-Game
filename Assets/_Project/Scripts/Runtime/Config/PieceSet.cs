using Game.Core.Board;
using UnityEngine;

namespace Game.Runtime.Config
{
    /// <summary>Which sprite shows each gem colour (and its glowing version). Read-only at runtime. Special gems: see SpecialGemSet.</summary>
    [CreateAssetMenu(menuName = "Match3/Piece Set", fileName = "SO_PieceSet")]
    public sealed class PieceSet : ScriptableObject
    {
        [Header("Sprites")]
        [Tooltip("One sprite per colour, in this order: Green, Blue, Red, Purple, Yellow, White, Pink. Unused colours can stay empty.")]
        [SerializeField] private Sprite[] _sprites = new Sprite[BoardModel.MaxColorCount];

        [Tooltip("The same gems with a glowing rim, in the same order, shown while a gem is touched. Same size and framing as the sprites above.")]
        [SerializeField] private Sprite[] _glowSprites = new Sprite[BoardModel.MaxColorCount];

        /// <summary>The glowing version of a colour's sprite, or null if none is assigned.</summary>
        public Sprite GetGlowSprite(PieceColor color)
        {
            var index = (int)color - 1;
            if (index < 0 || index >= _glowSprites.Length)
                return null;

            return _glowSprites[index];
        }

        /// <summary>The sprite for a colour, or null if none is assigned.</summary>
        public Sprite GetSprite(PieceColor color)
        {
            var index = (int)color - 1;
            if (index < 0 || index >= _sprites.Length)
                return null;

            return _sprites[index];
        }
    }
}
