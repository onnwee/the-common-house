using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CommonHouse.Story
{
    /// <summary>
    /// One season save with its previous good copy, and the state at the start of each episode reached,
    /// in a folder the caller names.
    /// </summary>
    public sealed class SeasonSaveStore
    {
        private readonly Season season;
        public string SavePath { get; }
        public string BackupPath => SavePath + ".bak";
        public bool Exists => File.Exists(SavePath) || File.Exists(BackupPath);

        public SeasonSaveStore(Season season, string root)
        {
            this.season = season ?? throw new ArgumentNullException(nameof(season));
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) throw new ArgumentException("Saves need an absolute folder.", nameof(root));
            SavePath = Path.Combine(root, "season.save");
        }

        public void Save(SeasonState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            // Never let a damaged primary replace the last good backup.
            if (File.Exists(SavePath) && TryRead(SavePath, out _, out _)) File.Copy(SavePath, BackupPath, true);
            Write(SavePath, state);
        }

        /// <summary>Writes beside the file first, so that a crash never leaves half a save.</summary>
        private static void Write(string path, SeasonState state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + ".new";
            File.WriteAllText(temporary, state.Write(), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        /// <summary>Loads the save, or the backup when the save is damaged. Files are never changed by loading.</summary>
        public SeasonState Load(out bool fromBackup)
        {
            fromBackup = false;
            if (TryRead(SavePath, out var state, out var problem)) return state;
            if (TryRead(BackupPath, out state, out _)) { fromBackup = true; return state; }
            throw new InvalidOperationException(problem ?? "There is no save to load.");
        }

        /// <summary>Remembers how the current episode began, so that it can be started again later.</summary>
        public void SaveEpisodeStart(SeasonState state) => Write(EpisodePath(state.EpisodeNumber), state);

        public bool HasEpisodeStart(int episode) => TryRead(EpisodePath(episode), out var state, out _) && state.EpisodeNumber == episode;

        public SeasonState LoadEpisodeStart(int episode)
        {
            if (TryRead(EpisodePath(episode), out var state, out var problem) && state.EpisodeNumber == episode) return state;
            throw new InvalidOperationException(problem ?? "That episode has not been reached.");
        }

        private string EpisodePath(int episode) => Path.Combine(Path.GetDirectoryName(SavePath), "episode-" + episode + ".save");

        /// <summary>Copies the save beside itself before the player goes back to an earlier episode.</summary>
        public void KeepCopy()
        {
            if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".previous", true);
        }

        /// <summary>Moves an old save aside when a new season starts, so that it can be recovered by hand.</summary>
        public void SetAside()
        {
            var paths = new List<string> { SavePath, BackupPath };
            for (var episode = 0; episode < season.Episodes.Count; episode++) paths.Add(EpisodePath(episode));
            foreach (var path in paths)
                if (File.Exists(path))
                {
                    if (File.Exists(path + ".previous")) File.Delete(path + ".previous");
                    File.Move(path, path + ".previous");
                }
        }

        private bool TryRead(string path, out SeasonState state, out string problem)
        {
            state = null;
            problem = null;
            if (!File.Exists(path)) return false;
            try
            {
                state = SeasonState.Read(season, File.ReadAllText(path));
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is IOException || exception is UnauthorizedAccessException)
            {
                problem = exception.Message;
                return false;
            }
        }
    }
}
