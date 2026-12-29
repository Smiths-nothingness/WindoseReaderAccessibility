using System;
using System.Text;

namespace WindoseReader
{
    internal enum EditOp { None, Navigate, SelectAll, Copy, Cut, Paste }

    // TextMeshPro keeps the real edit state, but screen readers cannot see it.
    // Remember the previous frame so copy/cut can recover the selection before
    // TMP's password-input branch clears the clipboard, then narrate the result.
    internal sealed class TextEditFeedback
    {
        private bool active;
        private string oldText = "";
        private int oldAnchor, oldFocus;
        private string oldClipboard = "";

        internal void Reset()
        {
            active = false;
            oldText = "";
            oldAnchor = oldFocus = 0;
            oldClipboard = "";
        }

        private static int Clamp(int index, int length)
        {
            return Math.Max(0, Math.Min(index, length));
        }

        private static string Selected(string text, int anchor, int focus)
        {
            int start = Clamp(Math.Min(anchor, focus), text.Length);
            int end = Clamp(Math.Max(anchor, focus), text.Length);
            return end > start ? text.Substring(start, end - start) : "";
        }

        private static string Readable(string value)
        {
            var result = new StringBuilder(value.Length);
            foreach (char c in value) result.Append(char.IsControl(c) ? ' ' : c);
            return result.ToString();
        }

        private static string Content(string text)
        {
            return text.Length == 0 ? Loc.T("login.edit.empty_value") : Readable(text);
        }

        internal string Observe(string text, int anchor, int focus, string clipboard, EditOp operation, out string clipboardWrite)
        {
            clipboardWrite = null;
            text = text ?? "";
            clipboard = clipboard ?? "";
            anchor = Clamp(anchor, text.Length);
            focus = Clamp(focus, text.Length);
            if (!active)
            {
                active = true;
                oldText = text; oldAnchor = anchor; oldFocus = focus; oldClipboard = clipboard;
                return null;
            }

            string result = null;
            switch (operation)
            {
                case EditOp.Copy:
                {
                    string copied = Selected(oldText, oldAnchor, oldFocus);
                    if (copied.Length == 0)
                    {
                        clipboardWrite = oldClipboard;
                        result = Loc.T("login.edit.no_selection");
                    }
                    else
                    {
                        clipboardWrite = copied;
                        result = Loc.T("login.edit.copied", copied.Length, Readable(copied));
                    }
                    break;
                }
                case EditOp.Cut:
                {
                    string cut = Selected(oldText, oldAnchor, oldFocus);
                    if (cut.Length == 0)
                    {
                        clipboardWrite = oldClipboard;
                        result = Loc.T("login.edit.no_selection");
                    }
                    else
                    {
                        clipboardWrite = cut;
                        result = Loc.T("login.edit.cut", cut.Length, Readable(cut), Content(text));
                    }
                    break;
                }
                case EditOp.Paste:
                    if (clipboard.Length == 0) result = Loc.T("login.edit.clipboard_empty");
                    else if (text == oldText && anchor == oldAnchor && focus == oldFocus)
                        result = Loc.T("login.edit.paste_unchanged", Content(text));
                    else
                        result = Loc.T("login.edit.pasted", Content(text), focus, text.Length);
                    break;
                case EditOp.SelectAll:
                    if (text.Length == 0) result = Loc.T("login.edit.empty");
                    else result = Loc.T("login.edit.select_all", text.Length, Readable(text));
                    break;
                default:
                    if (text != oldText)
                    {
                        result = text.Length == 0
                            ? Loc.T("login.edit.cleared")
                            : Loc.T("login.edit.changed", Content(text), focus, text.Length);
                    }
                    else if (anchor != oldAnchor || focus != oldFocus)
                    {
                        string selected = Selected(text, anchor, focus);
                        result = selected.Length > 0
                            ? Loc.T("login.edit.selected", selected.Length, Readable(selected))
                            : text.Length == 0 ? Loc.T("login.edit.empty") : Loc.T("login.edit.caret", focus, text.Length);
                    }
                    else if (operation == EditOp.Navigate)
                    {
                        result = text.Length == 0 ? Loc.T("login.edit.empty") : Loc.T("login.edit.caret", focus, text.Length);
                    }
                    break;
            }
            oldText = text; oldAnchor = anchor; oldFocus = focus;
            oldClipboard = clipboardWrite ?? clipboard;
            return result;
        }
    }
}
