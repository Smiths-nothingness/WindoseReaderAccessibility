using System;
using System.IO;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ReaderTests")]

namespace WindoseReader
{
    public static class Speech
    {
        private static readonly Reader Policy = new Reader();
        internal static readonly Review History = new Review();
        internal static bool Browsing;
        private static bool warned, ready;
        private static string startup, lastStatus;

        public static void Ready()
        {
            try
            {
                if (!ready)
                {
                    ready = Speak(Loc.T("speech.ready"), false);
                    startup = ready ? "accepted Prism/" + Prism.Name : "not-ready";
                    Status(startup);
                }
                Navigator.Install();
            }
            catch (Exception ex) { Fault(ex.GetType().Name); }
        }

        // One overwritten line. Only fixed categories, positions and backend
        // names, never user input, control text, messages, paths or stack traces.
        private static void Status(string result)
        {
            if (lastStatus == result) return;
            try
            {
                string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                File.WriteAllText(Path.Combine(root, "WindoseReader.status"), "WindoseReader startup " + result);
                lastStatus = result;
            }
            catch (Exception) { }
        }
        internal static void Report(string kind, int position, int count, bool moved)
        {
            if (ready && count > 0)
            {
                Status(startup + " menu=" + Prism.Name + " view=" + kind + " pos=" + position + "/" + count + " moved=" + (moved ? "1" : "0"));
                Automation.OnReport(kind, position, count, moved);
            }
        }
        internal static void Fault(string type) { Status(startup + " navigation-error=" + type); }

        public static void Cell(string text, ref int pending, int sender)
        {
            int kind = pending;
            pending = 0;
            if (kind == 0) return;
            try
            {
                string line = Policy.Cell(text, kind, sender, Environment.TickCount);
                if (kind == Reader.NewMessage) History.Add(line);
                if (!History.Active && (kind == Reader.NewMessage || !Browsing)) Speak(line, false);
            }
            catch (Exception) { Warn(); }
        }
        public static void Close(int kind)
        {
            try { Policy.Close(kind, Environment.TickCount); }
            catch (Exception) { Warn(); }
        }
        internal static string FreshDialog(string text)
        {
            return Policy.Dialog(text, Environment.TickCount) == null ? "" : text;
        }
        internal static void Caption(string line)
        {
            try
            {
                if (string.IsNullOrEmpty(line)) return;
                History.Add(line);
                if (!History.Active) Speak(line, false);
            }
            catch (Exception) { Warn(); }
        }
        public static void Dialog(string text)
        {
            try { Speak(Policy.Dialog(text, Environment.TickCount), false); }
            catch (Exception) { Warn(); }
        }
        internal static bool Speak(string line, bool interrupt = true)
        {
            if (string.IsNullOrEmpty(line)) return false;
            try
            {
                if (!Prism.TrySpeak(line, interrupt)) { Warn(); return false; }
                Automation.OnSpeech(line, interrupt);
                warned = false;
                return true;
            }
            catch (Exception) { Warn(); return false; }
        }
        private static void Warn()
        {
            if (warned) return;
            warned = true;
            try { UnityEngine.Debug.Log("[WindoseReader] Prism unavailable"); } catch (Exception) { }
        }
    }
}
