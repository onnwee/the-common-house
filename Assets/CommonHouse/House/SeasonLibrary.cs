using System;
using System.Linq;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Loads the season's text files once.</summary>
    public static class SeasonLibrary
    {
        /// <summary>Files whose names start with this hold what is there in every chapter.</summary>
        private const string Always = "house";
        private static Season season;

        public static Season Season => season ?? (season = Load());

        private static Season Load()
        {
            var episodes = Resources.LoadAll<TextAsset>("Season").Select(asset => (asset.name, Episode: EpisodeParser.Parse(asset.name, asset.text))).ToArray();
            if (episodes.Length == 0) throw new InvalidOperationException("The season's content files are missing from Resources/Season.");
            return new Season(episodes.Where(item => !item.name.StartsWith(Always, StringComparison.Ordinal)).Select(item => item.Episode),
                episodes.Where(item => item.name.StartsWith(Always, StringComparison.Ordinal)).OrderBy(item => item.name, StringComparer.Ordinal).Select(item => item.Episode).ToArray());
        }

        /// <summary>Where a season is saved on this computer.</summary>
        public static SeasonSaveStore Saves => new SeasonSaveStore(Season, System.IO.Path.Combine(Application.persistentDataPath, "season"));
    }

    /// <summary>What the title screen asked the house to do. The house reads it once when it starts.</summary>
    public static class HouseLaunch
    {
        public enum Kind { Continue, New, Episode }
        public static Kind Request { get; private set; }
        public static int Episode { get; private set; }

        public static void Set(Kind request, int episode = 0)
        {
            Request = request;
            Episode = episode;
        }
    }
}
