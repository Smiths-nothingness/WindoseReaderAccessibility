using System;
using System.Runtime.InteropServices;
using System.Text;

namespace WindoseReader
{
    // Owner of a private Prism context and one registry_create handle. UI thread
    // calls may race domain shutdown, so release the backend before its context.
    internal static class Prism
    {
        private const string Dll = "prism.dll";
        private const CallingConvention Cdecl = CallingConvention.Cdecl;
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern IntPtr prism_init(IntPtr config);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern void prism_shutdown(IntPtr ctx);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern ulong prism_registry_id(IntPtr ctx, byte[] name);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern IntPtr prism_registry_create(IntPtr ctx, ulong id);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern int prism_backend_initialize(IntPtr instance);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern int prism_backend_speak(IntPtr instance, byte[] utf8, int interrupt);
        [DllImport(Dll, CallingConvention=Cdecl)] private static extern void prism_backend_free(IntPtr instance);

        // Screen readers only. Never request the SAPI or OneCore backends.
        private static readonly string[] Candidates = { "NVDA", "ZDSR", "BoyPCReader", "JAWS", "PCTalker", "ZoomText", "SenseReader", "SystemAccess", "WindowEyes" };
        private static readonly object Gate = new object();
        private static IntPtr context, backend;
        private static bool stopping, waiting;
        private static int failedAt;
        internal static string Name { get; private set; }

        static Prism()
        {
            AppDomain.CurrentDomain.DomainUnload += OnExit;
            AppDomain.CurrentDomain.ProcessExit += OnExit;
        }

        internal static byte[] Utf8(string value)
        {
            return Encoding.UTF8.GetBytes(value.Replace('\0', ' ') + "\0");
        }

        private static bool Open()
        {
            if (backend != IntPtr.Zero) return true;
            if (context == IntPtr.Zero) context = prism_init(IntPtr.Zero);
            if (context == IntPtr.Zero) return false;
            foreach (string name in Candidates)
            {
                ulong id = prism_registry_id(context, Utf8(name));
                if (id == 0) continue;
                IntPtr candidate = prism_registry_create(context, id);
                if (candidate == IntPtr.Zero) continue;
                try
                {
                    if (prism_backend_initialize(candidate) != 0) continue;
                    backend = candidate;
                    Name = name;
                    return true;
                }
                finally { if (backend != candidate) prism_backend_free(candidate); }
            }
            return false;
        }

        internal static bool TrySpeak(string text, bool interrupt = false)
        {
            lock (Gate)
            {
                if (stopping || (waiting && unchecked((uint)(Environment.TickCount - failedAt)) < 3000)) return false;
                if (Open() && (text == null || prism_backend_speak(backend, Utf8(text), interrupt ? 1 : 0) == 0))
                {
                    waiting = false;
                    return true;
                }
                Close();
                failedAt = Environment.TickCount;
                waiting = true;
                return false;
            }
        }

        private static void OnExit(object sender, EventArgs args)
        {
            lock (Gate) { stopping = true; Close(); }
        }

        internal static void Close()
        {
            lock (Gate)
            {
                IntPtr b = backend, c = context;
                backend = context = IntPtr.Zero;
                Name = null;
                if (b != IntPtr.Zero) prism_backend_free(b);
                if (c != IntPtr.Zero) prism_shutdown(c);
            }
        }
    }
}
