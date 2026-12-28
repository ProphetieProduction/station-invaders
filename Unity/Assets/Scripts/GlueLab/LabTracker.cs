#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace StationInvaders.Lab
{
    internal sealed class LabTracker : IDisposable
    {
        [Serializable] public class Point
        {
            public bool seen;
            public float x, y, size, pinch;
        }

        [Serializable] public class Frame
        {
            public Point left, right, head;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The headset owns its tracking. No webcam service, Python or child process.
        public Frame Current => null;
        public bool Active => false;
        public string Status => "PICO XR";
        public void Toggle() {}
        public void Poll() {}
        public void Dispose() {}
#else
        Process process;
        string latest;
        float lastSeen;
        public Frame Current { get; private set; }
        public bool Active => process != null;
        public string Status { get; private set; } = "Camera off";

        public void Toggle()
        {
            if (Active)
            {
                Dispose();
                return;
            }
            var project = new DirectoryInfo(Application.dataPath).Parent;
            while (project != null && !File.Exists(Path.Combine(project.FullName, "Tools/glue_camera.py")))
                project = project.Parent;
            if (project?.Parent == null)
            {
                Status = "Missing Tools/glue_camera.py";
                return;
            }
            var start = new ProcessStartInfo
            {
                FileName = Path.Combine(project.Parent.FullName, ".glue-camera/Scripts/python.exe"),
                WorkingDirectory = project.FullName,
                Arguments = "-u Tools/glue_camera.py",
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardInput = true
            };
            try
            {
                process = Process.Start(start);
                process.OutputDataReceived += Receive;
                process.BeginOutputReadLine();
                lastSeen = Time.realtimeSinceStartup;
                Status = "Starting camera...";
            }
            catch (Exception error)
            {
                Dispose();
                Status = "Tracker unavailable";
                UnityEngine.Debug.LogWarning(error.Message);
            }
        }

        void Receive(object sender, DataReceivedEventArgs args)
        {
            if (sender == process && args.Data != null)
                System.Threading.Interlocked.Exchange(ref latest, args.Data);
        }

        public void Poll()
        {
            if (!Active) return;
            float age = Time.realtimeSinceStartup - lastSeen;
            if (process.HasExited || age > 12)
            {
                Dispose();
                Status = "Camera unavailable - C to retry";
                return;
            }
            string line = System.Threading.Interlocked.Exchange(ref latest, null);
            if (line != null)
            {
                Current = JsonUtility.FromJson<Frame>(line);
                lastSeen = Time.realtimeSinceStartup;
                Status = "Camera on";
            }
            else if (age > .35f) Current = null;
        }

        public void Dispose()
        {
            Current = null;
            Status = "Camera off";
            if (process == null) return;
            process.OutputDataReceived -= Receive;
            if (!process.HasExited)
            {
                process.StandardInput.Close();
                if (!process.WaitForExit(350)) process.Kill();
            }
            process.Dispose();
            process = null;
            latest = null;
        }
#endif
    }
}
#endif
