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
    }
}
