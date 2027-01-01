using System;
using System.IO;
using Suret.Core;
using Suret.Data;
using UnityEngine;

namespace Suret.Game
{
    /// <summary>The one file on the disk that outlives the game.</summary>
    public sealed class SaveFile
    {
        private readonly string _path;

        /// <param name="path">Null: nothing is written. The bot plays like this, so it never touches the player's souls.</param>
        public SaveFile(string path) => _path = path;

        public static string UsualPath => Path.Combine(Application.persistentDataPath, "suret-save.json");

        public Saves Read()
        {
            if (_path == null || !File.Exists(_path)) return new Saves();
            try
            {
                return SavesJson.Read(File.ReadAllText(_path));
            }
            catch (Exception problem)
            {
                // Never throw a player's souls away: the file that could not be read is kept under another name.
                var kept = _path + ".broken";
                File.Copy(_path, kept, true);
                Debug.LogWarning("The save could not be read. It was kept as " + kept + ". " + problem.Message);
                return new Saves();
            }
        }

        /// <summary>First a new file, then it takes the place of the old one. If the power goes out in between, one of the two is whole.</summary>
        public void Write(Saves saves)
        {
            if (_path == null) return;
            var fresh = _path + ".new";
            File.WriteAllText(fresh, SavesJson.Write(saves));
            if (File.Exists(_path)) File.Replace(fresh, _path, null);
            else File.Move(fresh, _path);
        }
    }
}
