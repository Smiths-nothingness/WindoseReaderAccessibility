using System;
using System.Text;
using WindoseReader;

internal static class ReaderTests
{
    private static int count;
    private static void Expect(string actual, string expected)
    {
        if (actual != expected) throw new Exception("Failed");
        count++;
    }

    public static int Main(string[] args)
    {

        var r = new Reader();
        Expect(r.Cell("A", 0, 0, 0), null);
        Expect(r.Cell("A", 1, 3, 1), null);
        Expect(r.Cell(" <sprite=1> ", 1, 0, 1), null);
        Expect(r.Cell("<color=#fff><b>A</b></color><br>B", 1, 0, 2), "对方，A B");
        Expect(r.Cell("A B", 1, 0, 3), null);
        Expect(r.Cell("A B", 1, 1, 4), "我，A B");
        Expect(Reader.Clean("1 < 2 > 0"), "1 < 2 > 0");
        Expect(r.Cell("X", 2, 1, 10), "X");
        Expect(r.Cell("X", 3, 1, 11), null);
        Expect(r.Cell("X", 2, 1, 12), "X");
        Expect(r.Cell("X", 3, 1, 13), null);
        Expect(r.Cell("Y", 2, 1, 14), "Y");
        Expect(r.Cell("X", 1, 0, 15), "对方，X");
        r.Close(2, 40000);
        r.Close(3, 40001);
        Expect(r.Cell("X", 1, 1, 40500), null);
        Expect(r.Cell("X", 1, 1, 42500), "我，X");
        Expect(r.Cell("Y", 3, 1, 43000), "Y");
        r.Close(3, 43100);
        r.Close(3, 48000);
        Expect(r.Cell("Y", 1, 1, 49000), "我，Y");
        Expect(r.Cell("Z", 3, 1, 51000), "Z");
        Expect(r.Cell("Z", 1, 1, 52000), null);
        Expect(r.Dialog("D", int.MaxValue), "D");
        Expect(r.Dialog("D", int.MinValue + 99), null);
        Expect(r.Dialog("D", int.MinValue + 2100), "D");
        var focus = new Focus();
        var ids = new System.Collections.Generic.List<int> { 11, 22, 33 };
        Expect(focus.Sync("menu", ids).ToString(), "True");
        Expect(focus.Index.ToString(), "0");
        Expect(focus.Sync("menu", ids).ToString(), "False");
        focus.Move(Key.Previous, ids); Expect(focus.Index.ToString(), "2");
        focus.Move(Key.Right, ids); Expect(focus.Index.ToString(), "0");
        focus.Move(Key.Last, ids); Expect(focus.Index.ToString(), "2");
        focus.Move(Key.First, ids); Expect(focus.Index.ToString(), "0");
        focus.Move(Key.Next, ids); Expect(focus.Index.ToString(), "1");
        Expect(focus.Sync("dialog", ids).ToString(), "True");
        Expect(focus.Index.ToString(), "0");
        focus.Sync("menu", ids); Expect(focus.Index.ToString(), "1");
        ids.RemoveAt(0); Expect(focus.Sync("menu", ids).ToString(), "False");
        Expect(focus.Index.ToString(), "0");
        ids.RemoveAt(0); Expect(focus.Sync("menu", ids).ToString(), "True");
        ids.Clear(); focus.Sync("menu", ids); focus.Move(Key.Last, ids);
        Expect(focus.Index.ToString(), "-1");
        Expect(Focus.Step(0, 2, Key.Left, false).ToString(), "0");
        Expect(Focus.Step(1, 2, Key.Right, false).ToString(), "1");
        Expect(Focus.Describe("A"), "A");
        Expect(Focus.Describe(" 保留正文  "), " 保留正文  ");
        Expect(Focus.Describe(""), "");
        Expect(Focus.Describe(null), "");
        Expect(Focus.Describe("登录"), "登录");
        Expect(Focus.Describe("已选中"), "已选中");
        Expect(Focus.Describe("滑块，50%"), "滑块，50%");
        Expect(Focus.ShortcutName("A", "ControlPanel"), "A");
        Expect(Focus.ShortcutName("", "ControlPanel"), "设置");
        Expect(Focus.ShortcutName("", "ShutDownDialog"), "关机");
        Expect(Focus.ShortcutName("", "RebootDialog"), "重新启动");
        Expect(Focus.ShortcutName("", "MyPicture"), "我的图片");
        var history = new Review();
        Expect(history.Read(Key.Review), "暂时没有可回顾的消息");
        for (int i = 0; i <= 40; i++) history.Add(i.ToString());
        Expect(history.Read(Key.Review), "40");
        Expect(history.Read(Key.Previous), "39");
        Expect(history.Read(Key.First), "1");
        history.Close(); Expect(history.Active.ToString(), "False");
        Expect(Reader.Clean("<br>"), "");
        Expect(Reader.TweetLabel("A", "B", "C"), "A。B。C");
        Expect(Reader.TweetLabel(" <b>A</b> ", "<color=#fff>B</color><br>C", ""), "A。B C");
        Expect(Reader.TweetLabel("", "B", ""), "B");
        Expect(Reader.TweetLabel("", " <sprite=1> ", ""), "");
        Expect(Reader.StatusSummary("", 12345, 5, 100, 40, 100, 15, 100),
            "当前状态：粉丝 12345，压力 5/100，好感度 40/100，阴暗度 15/100。");
        Expect(Reader.StatusSummary("", 0, 100, 100, 0, 100, 100, 0),
            "当前状态：粉丝 0，压力 100/100，好感度 0/100，阴暗度 100。");
        Expect(Reader.StatusSummary("第 3 天", 12, 5, 100, 40, 100, 15, 100),
            "日期：第 3 天。当前状态：粉丝 12，压力 5/100，好感度 40/100，阴暗度 15/100。");
        Expect(Reader.LiveSummary("标题", "123 人观看", "普通", "开始读评论", "你好。", 42),
            "直播标题：标题。观看信息：123 人观看。当前速度或提示：普通。评论模式：开始读评论。进度：42%。当前字幕：你好。");
        Expect(Reader.LiveSummary("", "", "", "", " <color=#fff>A</color> ", -1),
            "当前字幕：A。");
        var captions = new CaptionBuffer();
        Expect(captions.Observe(null, 0f), null);
        Expect(captions.Observe("你", 0f), null);
        Expect(captions.Observe("你好", .1f), null);
        Expect(captions.Observe("你好。", .2f), null);
        Expect(captions.Observe("你好。", .4f), null);
        Expect(captions.Observe("你好。", .7f), "你好。");
        Expect(captions.Observe("你好。", 1f), null);
        Expect(captions.Observe("再", 1.1f), null);
        Expect(captions.Observe("再见", 1.2f), null);
        Expect(captions.Observe("", 1.3f), "再见");
        Expect(captions.Observe("", 1.4f), null);
        var captions2 = new CaptionBuffer();
        Expect(captions2.Observe("甲", 0f), null);
        Expect(captions2.Observe("乙", .1f), "甲");
        Expect(captions2.Observe("", .2f), "乙");
        var captions3 = new CaptionBuffer();
        Expect(captions3.Observe("甲", 0f), null);
        Expect(captions3.Observe("乙", .1f), "甲");
        Expect(captions3.Observe("乙", .6f), "乙");
        Expect(captions3.Observe("乙", 1.2f), null);
        Expect(Reader.StampName("OK"), "OK");
        Expect(Reader.StampName("Saikouka"), "太棒了");
        Expect(Reader.StampName("Bujisibou"), "我死了");
        Expect(Reader.StampName("AmeStamp_zzz"), "");
        Expect(Reader.JineLine("ame", "<b>你好</b>", "None"), "对方，你好");
        Expect(Reader.JineLine("pi", "收到", "None"), "我，收到");
        Expect(Reader.JineLine("timeSeparator", "晚上", "None"), "晚上");
        Expect(Reader.JineLine("pi", "", "Love"), "我，表情：永远爱你");
        Expect(Reader.JineLine("ame", "", "AmeStamp_zzz"), "对方，表情");
        Expect(Reader.JineLine("ame", "", "None"), "");
        Expect(Reader.PasswordField(""), "密码输入框，当前未输入");
        Expect(Reader.PasswordField("<b>abc</b>"), "密码输入框，已输入：abc");
        Expect(Loc.T("webcam.pet"), "摸摸糖糖");
        Expect(Loc.T("jine.send"), "发送消息");
        var edit = new TextEditFeedback();
        string clipboard;
        Expect(edit.Observe("abc", 3, 3, "seed", EditOp.None, out clipboard), null);
        Expect(clipboard, null);
        Expect(edit.Observe("abc", 3, 3, "seed", EditOp.Navigate, out clipboard), "光标前有 3 个字符，共 3 个字符。");
        Expect(edit.Observe("abc", 2, 2, "seed", EditOp.None, out clipboard), "光标前有 2 个字符，共 3 个字符。");
        Expect(edit.Observe("abc", 0, 2, "seed", EditOp.None, out clipboard), "已选择 2 个字符：ab。");
        Expect(edit.Observe("abc", 0, 3, "seed", EditOp.SelectAll, out clipboard), "已全选，共 3 个字符：abc。");
        var editCopy = new TextEditFeedback();
        Expect(editCopy.Observe("secret", 0, 6, "seed", EditOp.None, out clipboard), null);
        Expect(editCopy.Observe("secret", 0, 6, "", EditOp.Copy, out clipboard), "已复制 6 个字符：secret。");
        Expect(clipboard, "secret");
        var editEmptyCopy = new TextEditFeedback();
        Expect(editEmptyCopy.Observe("abc", 3, 3, "keep", EditOp.None, out clipboard), null);
        Expect(editEmptyCopy.Observe("abc", 3, 3, "", EditOp.Copy, out clipboard), "没有选中文本。");
        Expect(clipboard, "keep");
        var editCut = new TextEditFeedback();
        Expect(editCut.Observe("abcdef", 1, 4, "old", EditOp.None, out clipboard), null);
        Expect(editCut.Observe("aef", 1, 1, "", EditOp.Cut, out clipboard), "已剪切 3 个字符：bcd。当前内容：aef。");
        Expect(clipboard, "bcd");
        var editPaste = new TextEditFeedback();
        Expect(editPaste.Observe("ac", 1, 1, "x", EditOp.None, out clipboard), null);
        Expect(editPaste.Observe("abc", 2, 2, "b", EditOp.Paste, out clipboard), "已粘贴。当前内容：abc。光标前有 2 个字符，共 3 个字符。");
        Expect(clipboard, null);
        var editNoPaste = new TextEditFeedback();
        Expect(editNoPaste.Observe("ac", 1, 1, "x", EditOp.None, out clipboard), null);
        Expect(editNoPaste.Observe("ac", 1, 1, "", EditOp.Paste, out clipboard), "剪贴板为空，没有粘贴。");
        var editTyped = new TextEditFeedback();
        Expect(editTyped.Observe("a", 1, 1, "", EditOp.None, out clipboard), null);
        Expect(editTyped.Observe("ab", 2, 2, "", EditOp.None, out clipboard), "当前内容：ab。光标前有 2 个字符，共 2 个字符。");
        Expect(editTyped.Observe("", 0, 0, "", EditOp.None, out clipboard), "输入框已清空。");
        var editEmptyAll = new TextEditFeedback();
        Expect(editEmptyAll.Observe("", 0, 0, "", EditOp.None, out clipboard), null);
        Expect(editEmptyAll.Observe("", 0, 0, "", EditOp.SelectAll, out clipboard), "输入框为空。");
        Expect(Reader.TopicLabel("杂谈", "深夜杂谈"), "杂谈，深夜杂谈");
        Expect(Reader.TopicLabel("杂谈", ""), "杂谈");
        Expect(Reader.TopicLabel("", "深夜杂谈"), "深夜杂谈");
        Expect(Reader.TopicLabel("杂谈", "杂谈"), "杂谈");
        Expect(Reader.TopicLabel("", "???"), "???");
        Expect(Loc.T("speech.ready"), "读屏已就绪。按 F1 听操作说明。");
        Loc.ForceLanguage("en-US");
        Expect(Loc.T("speech.ready"), "Screen reader ready. Press F1 for instructions.");
        Expect(Reader.StatusSummary("Day 3", 12, 5, 100, 40, 100, 15, 100),
            "Date: Day 3. Current status: Followers 12, Stress 5/100, Affection 40/100, Darkness 15/100.");
        Expect(Reader.PasswordField(""), "Password box, empty");
        Expect(Loc.T("webcam.pet"), "Pet Ame");
        Expect(Loc.T("jine.send"), "Send message");
        var editEn = new TextEditFeedback();
        Expect(editEn.Observe("ab", 2, 2, "seed", EditOp.None, out clipboard), null);
        Expect(editEn.Observe("ab", 2, 2, "seed", EditOp.Navigate, out clipboard), "Caret after 2 of 2 characters.");
        Expect(editEn.Observe("ab", 0, 2, "seed", EditOp.None, out clipboard), "Selected 2 characters: ab.");
        Expect(editEn.Observe("ab", 0, 2, "", EditOp.Copy, out clipboard), "Copied 2 characters: ab.");
        Expect(clipboard, "ab");
        var editPasteEn = new TextEditFeedback();
        Expect(editPasteEn.Observe("ac", 1, 1, "x", EditOp.None, out clipboard), null);
        Expect(editPasteEn.Observe("abc", 2, 2, "b", EditOp.Paste, out clipboard), "Pasted. Current text: abc. Caret after 2 of 3 characters.");
        Expect(Reader.TopicLabel("Talk", "Late night"), "Talk, Late night");
        Expect(Loc.T("login.input_ended", "Done"), "Input ended. Done");
        Expect(Loc.T("collection.summary", 3, 5), "Opened archive 3: 5 images.");
        Loc.ForceLanguage("zh-CN");
        Expect(Loc.T("speech.ready"), "读屏已就绪。按 F1 听操作说明。");
        var ad = new TransformationDescription();
        Expect(ad.Observe(false, false, 0f), null);
        Expect(ad.Observe(true, false, 0f), "黑底上，深色双马尾的糖糖垂着眼，慢慢把双臂交叉挡在脸前。");
        Expect(ad.Observe(true, false, 2.2f), null);
        Expect(ad.Observe(true, false, 2.25f), "粉白星环中，糖糖的彩色指甲、条纹袖口、浅蓝水手服与发饰逐件换新。");
        Expect(ad.Observe(true, false, 7.49f), null);
        Expect(ad.Observe(true, false, 7.50f), "光芒散去，糖糖变身成超天酱：粉白双马尾、蓝眼睛，举着红手机眨眼、比心。");
        Expect(ad.Observe(true, false, 12.16f), null);
        Expect(ad.Observe(true, false, 12.17f), "超天酱坐在爱心舞台上，伸手指向订阅头像；带红色摄像机的直播按钮出现，画面渐暗。");
        Expect(ad.Observe(true, false, 15.3f), null);
        ad.Reset();
        Expect(ad.Observe(true, true, 0f), "黑底上，深色双马尾的糖糖垂着眼，慢慢把双臂交叉挡在脸前。");
        Expect(ad.Observe(true, true, 2.3f), "粉白星环中，糖糖的指甲、条纹袖口、黑红水手服与发饰逐件换新。");
        Expect(ad.Observe(true, true, 7.6f), "光芒散去，糖糖变身成超天酱：银白双马尾，穿黑红水手服，举着深色手机微笑。");
        Expect(ad.Observe(true, true, 12.3f), "超天酱坐在爱心舞台上，伸手指向订阅头像；带红色摄像机的直播按钮出现，画面渐暗。");
        Loc.ForceLanguage("en-US");
        ad.Reset();
        Expect(ad.Observe(true, false, 0f), "Against black, Ame, with dark twin tails, lowers her eyes and slowly crosses her arms over her face.");
        Loc.ForceLanguage(null);
        Expect(Loc.T("speech.ready"), "读屏已就绪。按 F1 听操作说明。");
        int pending = 0;
        Speech.Cell("A", ref pending, 0);
        pending = Reader.NewMessage;
        Speech.Cell("", ref pending, 1);
        if (pending != 0) throw new Exception("Cell marker not consumed");
        count++;
        Expect(Encoding.UTF8.GetString(Prism.Utf8("测试\0A")), "测试 A\0");
        Console.WriteLine("PASS: {0} reader checks", count);
        try
        {
            if (!Prism.TrySpeak(null)) throw new Exception("Prism initialization failed");
            Console.WriteLine("PASS: Prism initialized: " + Prism.Name);
            Prism.Close();
            Prism.Close();
            if (!Prism.TrySpeak(null)) throw new Exception("Prism reopen failed");
            if (args.Length == 1 && args[0] == "--speak")
            {
                if (!Prism.TrySpeak("读屏测试。")) throw new Exception("Prism speech failed");
                Console.WriteLine("PASS: Prism speech request accepted");
            }
            return 0;
        }
        finally { Prism.Close(); }
    }
}
