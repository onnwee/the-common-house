using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    public enum LampState { Off, Blinking, On }

    /// <summary>The lamps and cords of the night desk. It is a picture of the current call, so it is never saved.</summary>
    public sealed class Switchboard
    {
        public const int LineCount = 20;
        private readonly LampState[] lamps = new LampState[LineCount + 1];
        private readonly List<(int From, int To)> cords = new List<(int, int)>();

        public LampState this[int line] => lamps[line];
        public IReadOnlyList<(int From, int To)> Cords => cords;
        /// <summary>Raises with every change, so that whoever draws the board knows.</summary>
        public int Changes { get; private set; }

        internal void Set(int line, LampState state)
        {
            if (line < 1 || line > LineCount) throw new ArgumentOutOfRangeException(nameof(line));
            lamps[line] = state;
            Changes++;
        }

        internal void Plug(int from, int to)
        {
            Unplug(from);
            cords.Add((from, to));
            lamps[to] = LampState.On;
            Changes++;
        }

        /// <summary>Pulls a caller's cord out of the line it was in, which goes dark.</summary>
        internal void Unplug(int from)
        {
            foreach (var cord in cords.Where(item => item.From == from).ToArray())
            {
                cords.Remove(cord);
                lamps[cord.To] = LampState.Off;
            }
            Changes++;
        }

        /// <summary>The lamps and cords as they are now, to be put back by the result.</summary>
        internal Action Remember()
        {
            var wasLit = (LampState[])lamps.Clone();
            var were = cords.ToArray();
            return () =>
            {
                wasLit.CopyTo(lamps, 0);
                cords.Clear();
                cords.AddRange(were);
                Changes++;
            };
        }

        internal void Clear()
        {
            cords.Clear();
            Array.Clear(lamps, 0, lamps.Length);
            Changes++;
        }
    }
}
