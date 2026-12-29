using System;
using System.Collections.Generic;

namespace WindoseReader
{
    internal enum Key { None, Previous, Next, Left, Right, First, Last, Accept, Back, Repeat, Help, Review, Desktop, Status, Live }

    // Track identity, not position or label. Two equally named choices remain distinct.
    internal sealed class Focus
    {
        private readonly Dictionary<string, int> saved = new Dictionary<string, int>();
        private string page;
        private int item;
        internal int Index { get; private set; }

        internal bool Sync(string scope, List<int> ids)
        {
            bool changed = page != scope;
            if (changed)
            {
                page = scope;
                saved.TryGetValue(page, out item);
                Index = 0;
            }
            if (ids.Count == 0) { item = 0; Index = -1; return changed; }
            int found = ids.IndexOf(item);
            Index = found >= 0 ? found : Math.Max(0, Math.Min(Index, ids.Count - 1));
            changed |= item != ids[Index];
            Remember(ids);
            return changed;
        }

        internal void Move(Key key, List<int> ids)
        {
            if (ids.Count == 0) return;
            Index = Step(Index, ids.Count, key, true);
            Remember(ids);
        }

        private void Remember(List<int> ids)
        {
            if (saved.Count > 64) saved.Clear();
            saved[page] = item = ids[Index];
        }

        internal static int Step(int index, int count, Key key, bool wrap)
        {
            if (count == 0) return -1;
            if (key == Key.First) return 0;
            if (key == Key.Last) return count - 1;
            if (key == Key.Left || key == Key.Previous) index--;
            if (key == Key.Right || key == Key.Next) index++;
            return wrap ? (index + count) % count : Math.Max(0, Math.Min(index, count - 1));
        }

        // Menus and history read the current item only. Position and total are
        // deliberately omitted; F1/help and explicit summaries remain available.
        internal static string Describe(string name)
        {
            return name ?? "";
        }

        internal static string ShortcutName(string label, string app)
        {
            if (!string.IsNullOrEmpty(label)) return label;
            switch (app)
            {
                case "ControlPanel": return Loc.T("shortcut.control_panel");
                case "MyPicture": return Loc.T("shortcut.my_pictures");
                case "MyDocument": return Loc.T("shortcut.my_documents");
                case "RebootDialog": return Loc.T("shortcut.restart");
                case "ShutDownDialog": return Loc.T("shortcut.shutdown");
                case "LoadData": case "LoadDialog": return Loc.T("shortcut.load");
                case "Webcam": return Loc.T("shortcut.webcam");
                case "Jine": return Loc.T("shortcut.jine");
                case "Poketter": return Loc.T("shortcut.poketter");
                case "Pills": return Loc.T("shortcut.pills");
                case "Internet": return Loc.T("shortcut.internet");
                case "GoOut": return Loc.T("shortcut.go_out");
                case "Sleep": return Loc.T("shortcut.sleep");
                case "TaskManager": return Loc.T("shortcut.task_manager");
                case "TextEditor": return Loc.T("shortcut.notepad");
                case "Calendar": return Loc.T("shortcut.calendar");
                case "Mail": return Loc.T("shortcut.mail");
                case "Broadcast": return Loc.T("shortcut.broadcast");
                case "Login": return Loc.T("shortcut.login");
                case "None": return "";
                default: return app;
            }
        }
    }

    // Session only; no save-file reads or writes, and no access to LoadJine.
    internal sealed class Review
    {
        private readonly List<string> lines = new List<string>();
        private int cursor = -1;
        internal bool Active { get { return cursor >= 0; } }
        internal string Last { get { return lines.Count == 0 ? "" : lines[lines.Count - 1]; } }
        internal void Add(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (lines.Count == 40)
            {
                lines.RemoveAt(0);
                if (cursor > 0) cursor--;
            }
            lines.Add(text);
        }
        internal string Read(Key key)
        {
            if (lines.Count == 0) return Loc.T("review.empty");
            if (!Active) cursor = lines.Count - 1;
            else cursor = Focus.Step(cursor, lines.Count, key, false);
            return Focus.Describe(lines[cursor]);
        }
        internal void Close() { cursor = -1; }
    }
}
