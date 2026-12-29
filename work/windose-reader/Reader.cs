using System;
using System.Collections.Generic;
using System.Text;

namespace WindoseReader
{
    // Pure policy: no Unity dependencies, no disk logging, no game text in tests.
    internal sealed class Reader
    {
        internal const int NewMessage = 1, Option = 2, Option2D = 3;
        private const int EchoMs = 5000, MirrorMs = 1200;
        private readonly Choices normal = new Choices(), flat = new Choices();
        private int lastMessage, lastSender = -1, messageTime, lastDialog, dialogTime;
        private bool hasDialog;

        // Each view has its own ordinal. Compare across views, never collapse
        // two distinct choices with the same label in the same menu.
        private sealed class Choices
        {
            internal readonly List<int> Labels = new List<int>();
            internal int AddedAt, ClosedAt;
            internal bool Closed;

            internal void Close(int now)
            {
                if (Closed) return;
                Closed = true;
                ClosedAt = now;
            }

            internal bool Matches(int hash, int now)
            {
                return Labels.Contains(hash) && (Closed ? Recent(now, ClosedAt, EchoMs)
                                                        : Recent(now, AddedAt, 60000));
            }
        }

        private static bool Recent(int now, int then, uint window)
        {
            return unchecked((uint)(now - then)) < window;
        }

        internal void Close(int kind, int now)
        {
            if (kind == Option) normal.Close(now);
            if (kind == Option2D) flat.Close(now);
        }

        private static string Add(Choices current, Choices other, string label, int hash, int now)
        {
            if (current.Closed) current.Labels.Clear();
            current.Closed = false;
            current.AddedAt = now;
            int ordinal = current.Labels.Count;
            current.Labels.Add(hash);
            if (!other.Closed && ordinal < other.Labels.Count && other.Labels[ordinal] == hash &&
                Recent(now, other.AddedAt, MirrorMs)) return null;
            return label;
        }

        internal string Cell(string text, int kind, int sender, int now)
        {
            if (kind == 0) return null;
            string line = Clean(text);
            if (line.Length == 0) return null;
            int hash = line.GetHashCode();
            if (kind == Option) return Add(normal, flat, line, hash, now);
            if (kind == Option2D) return Add(flat, normal, line, hash, now);
            // JineUserType.ame = 0, pi = 1; the rest are separators.
            if (kind != NewMessage || (sender != 0 && sender != 1)) return null;
            if (lastSender == sender && lastMessage == hash && Recent(now, messageTime, MirrorMs)) return null;
            lastSender = sender;
            lastMessage = hash;
            messageTime = now;
            if (sender == 1 && (normal.Matches(hash, now) || flat.Matches(hash, now)))
            {
                // Consume one selection, not a permanent blacklist of labels.
                normal.Labels.Clear();
                flat.Labels.Clear();
                return null;
            }
            return Loc.T("reader.message", Loc.T(sender == 0 ? "reader.speaker.other" : "reader.speaker.me"), line);
        }

        internal string Dialog(string text, int now)
        {
            string line = Clean(text);
            if (line.Length == 0) return null;
            int hash = line.GetHashCode();
            if (hasDialog && lastDialog == hash && Recent(now, dialogTime, MirrorMs)) return null;
            hasDialog = true;
            lastDialog = hash;
            dialogTime = now;
            return line;
        }

        internal static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var result = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '<')
                {
                    int end = text.IndexOf('>', i + 1);
                    if (end > i + 1 && end - i <= 128)
                    {
                        string tag = text.Substring(i + 1, end - i - 1).Trim('/').ToLowerInvariant();
                        int sep = tag.IndexOfAny(new char[] { '=', ' ' });
                        if (sep >= 0) tag = tag.Substring(0, sep);
                        if (tag == "br") result.Append(' ');
                        if (tag == "br" || tag == "b" || tag == "i" || tag == "u" || tag == "s" ||
                            tag == "color" || tag == "size" || tag == "link" || tag == "sprite" ||
                            tag == "font" || tag == "alpha" || tag.StartsWith("#"))
                        {
                            i = end;
                            continue;
                        }
                    }
                }
                result.Append(text[i]);
            }
            return result.ToString().Trim();
        }

        // Poketter cells expose stable localized display fields. Keep only
        // author/body/date: the visible reaction counters animate per frame and
        // are deliberately excluded so a focused label never churns.
        internal static string TweetLabel(string user, string body, string date)
        {
            var parts = new List<string>(3);
            user = Clean(user);
            body = Clean(body);
            date = Clean(date);
            if (user.Length > 0) parts.Add(user);
            if (body.Length > 0) parts.Add(body);
            if (date.Length > 0) parts.Add(date);
            return string.Join(Loc.T("punct.sentence_separator"), parts.ToArray());
        }

        // Only the four player-facing values surfaced by StatusManager's
        // update/toast paths: followers, stress, affection, darkness.
        internal static string StatusSummary(string dayLabel, int follower, int stress, int stressMax,
            int love, int loveMax, int yami, int yamiMax)
        {
            dayLabel = Clean(dayLabel);
            var b = new StringBuilder();
            if (dayLabel.Length > 0) b.Append(Loc.T("status.date", dayLabel));
            b.Append(Loc.T("status.current"));
            b.Append(Loc.T("status.followers", follower));
            b.Append(Loc.T("status.separator"));
            AppendMeter(b, Loc.T("status.stress"), stress, stressMax);
            b.Append(Loc.T("status.separator"));
            AppendMeter(b, Loc.T("status.love"), love, loveMax);
            b.Append(Loc.T("status.separator"));
            AppendMeter(b, Loc.T("status.yami"), yami, yamiMax);
            return b.Append(Loc.T("status.end")).ToString();
        }

        private static void AppendMeter(StringBuilder b, string name, int value, int max)
        {
            b.Append(max > 0 ? Loc.T("status.meter", name, value, max) : Loc.T("status.value", name, value));
        }

        // Reflects only what the Live window is currently displaying. A
        // negative progress means the slider was unavailable, not zero.
        internal static string LiveSummary(string title, string detail, string speedOrPrompt,
            string commentMode, string subtitle, int progressPercent)
        {
            var parts = new List<string>();
            title = Clean(title);
            detail = Clean(detail);
            speedOrPrompt = Clean(speedOrPrompt);
            commentMode = Clean(commentMode);
            subtitle = Clean(subtitle);
            if (title.Length > 0) parts.Add(Loc.T("live.part_title", title));
            if (detail.Length > 0) parts.Add(Loc.T("live.part_detail", detail));
            if (speedOrPrompt.Length > 0) parts.Add(Loc.T("live.part_speed", speedOrPrompt));
            if (commentMode.Length > 0) parts.Add(Loc.T("live.part_comments", commentMode));
            if (progressPercent >= 0) parts.Add(Loc.T("live.part_progress", Math.Min(100, progressPercent)));
            parts.Add(subtitle.Length > 0 ? Loc.T("live.part_subtitle", subtitle) : Loc.T("live.no_subtitle"));
            string result = string.Join(Loc.T("punct.sentence_separator"), parts.ToArray());
            if (result.Length > 0 && Loc.T("punct.terminal_marks").IndexOf(result[result.Length - 1]) < 0) result += Loc.T("punct.sentence_end");
            return result.Length > 0 ? result : Loc.T("live.no_subtitle_full");
        }

        // Names for the fixed sticker buttons. JINE draws them as sprites without
        // any TMP label, so the accessibility layer supplies the meaning.
        internal static string StampName(string stamp)
        {
            switch (stamp)
            {
                case "OK": return Loc.T("stamp.ok");
                case "Saikouka": return Loc.T("stamp.saikouka");
                case "Pien": return Loc.T("stamp.pien");
                case "Waritodoudemoii": return Loc.T("stamp.waritodoudemoii");
                case "Gomen": return Loc.T("stamp.gomen");
                case "Bujisibou": return Loc.T("stamp.bujisibou");
                case "Love": return Loc.T("stamp.love");
                case "Sorena": return Loc.T("stamp.sorena");
                default: return "";
            }
        }

        // Format one displayed JINE cell for read-only history browsing. The
        // final localized TMP text is the body; stamps have no body text.
        internal static string JineLine(string userType, string text, string stamp)
        {
            text = Clean(text);
            if (userType != "ame" && userType != "pi") return text;
            string speaker = Loc.T(userType == "ame" ? "reader.speaker.other" : "reader.speaker.me");
            string name = StampName(stamp);
            if (name.Length > 0) return Loc.T("jine.stamp_named", speaker, name);
            if (!string.IsNullOrEmpty(stamp) && stamp != "None")
                return Loc.T("jine.stamp_unnamed", speaker, text.Length > 0 ? Loc.T("jine.stamp_detail", text) : "");
            return text.Length > 0 ? Loc.T("reader.message", speaker, text) : "";
        }

        internal static string PasswordField(string text)
        {
            text = Clean(text);
            return text.Length > 0 ? Loc.T("login.password_filled", text) : Loc.T("login.password_empty");
        }

        // Both strings are drawn by NetaChipAlpha outside its Button children.
        internal static string TopicLabel(string genre, string label)
        {
            genre = Clean(genre);
            label = Clean(label);
            if (genre.Length == 0) return label;
            if (label.Length == 0 || string.Equals(genre, label, StringComparison.Ordinal)) return genre;
            return Loc.T("topic.joined", genre, label);
        }
    }

    // DOText reveals a caption as a growing prefix. Buffer that prefix and
    // release each completed line exactly once, either after it has been
    // stable for a short dwell or when the next line/reset supersedes it.
    internal sealed class CaptionBuffer
    {
        private const float SettleSeconds = .45f;
        private string pending = "";
        private float changedAt;
        private bool emitted;

        internal void Reset()
        {
            pending = "";
            emitted = false;
        }

        internal string Observe(string raw, float now)
        {
            raw = raw ?? "";
            if (raw.Length == 0)
            {
                string done = emitted ? null : Ready(pending);
                pending = "";
                emitted = false;
                return done;
            }
            if (pending.Length > 0 && raw.Length >= pending.Length && raw.StartsWith(pending, StringComparison.Ordinal))
            {
                if (raw.Length > pending.Length)
                {
                    pending = raw;
                    changedAt = now;
                    emitted = false;
                    return null;
                }
                if (!emitted && now - changedAt >= SettleSeconds)
                {
                    emitted = true;
                    return Ready(pending);
                }
                return null;
            }
            if (pending.Length == 0)
            {
                pending = raw;
                changedAt = now;
                emitted = false;
                return null;
            }
            string previous = emitted ? null : Ready(pending);
            pending = raw;
            changedAt = now;
            emitted = false;
            return previous;
        }

        private static string Ready(string raw)
        {
            string text = Reader.Clean(raw);
            return text.Length > 0 ? text : null;
        }
    }
}
