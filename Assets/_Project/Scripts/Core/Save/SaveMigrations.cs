namespace Game.Core.Save
{
    /// <summary>
    /// The real upgrade steps of the save format, in order. Add a step here (and to Create) whenever the file format
    /// changes; never edit or remove an old step, because players on old versions still go through it.
    /// </summary>
    public static class SaveMigrations
    {
        /// <summary>Version 1 had only the stars. Version 2 adds coins and hammers, which start at zero for old players.</summary>
        public static SaveSnapshot V1ToV2(SaveSnapshot old)
        {
            return new SaveSnapshot(2, old.LevelStars, 0, 0);
        }

        /// <summary>Version 3 adds the ids of delivered store purchases, so a purchase is never delivered twice. Old players start with none.</summary>
        public static SaveSnapshot V2ToV3(SaveSnapshot old)
        {
            return new SaveSnapshot(3, old.LevelStars, old.Coins, old.Hammers, new string[0]);
        }

        /// <summary>The migrator the game uses: every step, in order.</summary>
        public static SaveMigrator Create()
        {
            return new SaveMigrator(V1ToV2, V2ToV3);
        }
    }
}
