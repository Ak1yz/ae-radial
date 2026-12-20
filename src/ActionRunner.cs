using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace AeRadial
{
    static class ActionRunner
    {
        const string ShapeLayerJsx = @"(function () {
    var comp = app.project ? app.project.activeItem : null;
    if (!comp || !(comp instanceof CompItem)) { return; }
    app.beginUndoGroup(""New Shape Layer"");
    try {
        if (typeof comp.layers.addShape === ""function"") {
            comp.layers.addShape();
        } else {
            var id = 0;
            try { id = app.findMenuCommandId(""Shape Layer""); } catch (e) {}
            if (!id) { try { id = app.findMenuCommandId(""形状图层""); } catch (e2) {} }
            if (id) { app.executeCommand(id); }
        }
    } catch (err) {
    } finally {
        app.endUndoGroup();
    }
})();
";

        public static void Run(WheelItem item)
        {
            if (item == null) return;
            Thread.Sleep(20);
            if (item.Keys != null && item.Keys.Length > 0)
            {
                SendChord(item.Keys);
            }
            else if (item.Script == "newShapeLayer")
            {
                RunScript(EnsureScript("newShapeLayer.jsx", ShapeLayerJsx));
            }
        }

        static void SendChord(int[] keys)
        {
            int last = keys.Length - 1;
            for (int i = 0; i < last; i++)
            {
                Native.keybd_event((byte)keys[i], 0, 0, UIntPtr.Zero);
                Thread.Sleep(12);
            }
            Native.keybd_event((byte)keys[last], 0, 0, UIntPtr.Zero);
            Thread.Sleep(20);
            Native.keybd_event((byte)keys[last], 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(12);
            for (int i = last - 1; i >= 0; i--)
            {
                Native.keybd_event((byte)keys[i], 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
                Thread.Sleep(12);
            }
        }

        static string EnsureScript(string name, string text)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AeRadial");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            if (!File.Exists(path)) File.WriteAllText(path, text, new UTF8Encoding(true));
            return path;
        }

        static void RunScript(string jsxPath)
        {
            string ae = AeWindow.FindExecutable();
            if (string.IsNullOrEmpty(ae)) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(ae, "-r \"" + jsxPath + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }
}
