namespace Game.Core.Save
{
    /// <summary>Turns save data into text and back. The engine's JSON tools live behind it, so Core stays free of them.</summary>
    public interface ISaveSerializer
    {
        string ToJson(SaveSnapshot snapshot);

        /// <summary>Returns false (and a null snapshot) when the text is not a readable save. It never throws.</summary>
        bool TryFromJson(string json, out SaveSnapshot snapshot);
    }
}
