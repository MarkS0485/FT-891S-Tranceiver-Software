using System;
using System.Collections.Generic;
using YAESU_FT_891_Front_End;

namespace FT891S_CatControl
{
    /// <summary>
    /// The set of CAT transport engines the user can pick from at runtime, and which
    /// one is active. Adding a new engine is a single entry here; nothing else in the
    /// app changes because everything talks to <see cref="ICatChannel"/>.
    /// </summary>
    public static class CatChannelRegistry
    {
        /// <summary>One selectable engine: its display name and how to create it.</summary>
        public sealed class Entry
        {
            public string Name { get; }
            public Func<MainWindow, ICatChannel> Create { get; }

            public Entry(string name, Func<MainWindow, ICatChannel> create)
            {
                Name = name;
                Create = create;
            }
        }

        private static readonly List<Entry> _entries = new List<Entry>
        {
            // The built-in serial engine reuses the app's existing serial port so its
            // asynchronous data-received path (the tutorial's reply handling) is kept.
            new Entry("Built-in serial (tutorial engine)",
                      window => window.fT891S_SerialPort),

            // Mark's FT891.Core library drives the radio instead. Its engine handles
            // connection, framing, pacing and retry; replies come back per request.
            new Entry("FT891.Core library (over serial)",
                      window => new FT891CoreCatChannel()),
        };

        /// <summary>All engines available to choose from.</summary>
        public static IReadOnlyList<Entry> Available => _entries;

        /// <summary>Name of the engine to use (defaults to the built-in serial one).</summary>
        public static string SelectedName { get; set; } = "Built-in serial (tutorial engine)";

        /// <summary>Create the currently-selected transport channel.</summary>
        public static ICatChannel Create(MainWindow window)
        {
            Entry entry = _entries.Find(e => e.Name == SelectedName) ?? _entries[0];
            return entry.Create(window);
        }

        /// <summary>Register an additional engine.</summary>
        public static void Register(Entry entry) => _entries.Add(entry);
    }
}
