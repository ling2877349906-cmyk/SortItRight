using System.Linq;
using UnityEngine;

namespace SortItRight
{
    /// <summary>Shared switch for the automated demo recording (enabled by the -recordDemo argument).</summary>
    public static class DemoSession
    {
        private static bool? _recording;

        public static bool IsRecording
        {
            get
            {
                if (!_recording.HasValue)
                    _recording = System.Environment.GetCommandLineArgs().Contains("-recordDemo");
                return _recording.Value;
            }
        }

        /// <summary>Optional -demoChapter=N argument (1 Conveyor, 2 Classic, 3 Rainy, 4 Night).</summary>
        public static int ChapterToRecord
        {
            get
            {
                foreach (string arg in System.Environment.GetCommandLineArgs())
                {
                    if (arg.StartsWith("-demoChapter="))
                    {
                        if (int.TryParse(arg.Substring("-demoChapter=".Length), out int n)) return n;
                    }
                }
                return 1;
            }
        }
    }
}
