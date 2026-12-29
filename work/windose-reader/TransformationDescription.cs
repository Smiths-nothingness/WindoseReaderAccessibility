using System;

namespace WindoseReader
{
    // Audio-description cues for App_BankView's 15.35 s BankAnimation.
    // Times come from the 12 fps PPtr keyframes in defaultlocalgroup:
    // frame 0 dark Ame; frame 27 pink flash; frame 89/90 new form;
    // frame 146 heart stage; frame 177 fade to black. The four cues stay
    // short enough to fit the animation and are emitted once per playback.
    internal sealed class TransformationDescription
    {
        private static readonly float[] CueSeconds = { 0f, 2.25f, 7.50f, 12.17f };
        private bool inside;
        private bool dark;
        private int next;
        private float last = -1f;

        internal void Reset()
        {
            inside = false;
            next = 0;
            last = -1f;
        }

        internal string Observe(bool active, bool dark, float seconds)
        {
            if (!active) { Reset(); return null; }
            if (!inside || this.dark != dark || seconds < last - .2f)
            {
                inside = true;
                this.dark = dark;
                next = 0;
            }
            last = seconds;
            if (next >= CueSeconds.Length || seconds + .001f < CueSeconds[next]) return null;
            int cue = next++;
            return Loc.T((dark ? "ad.bank.dark." : "ad.bank.normal.") + (cue + 1).ToString());
        }
    }
}
