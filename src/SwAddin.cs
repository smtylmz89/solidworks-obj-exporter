using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SolidWorks.Interop.swpublished;

namespace SwObjExporter
{
    /// <summary>
    /// SOLIDWORKS add-in: saves the active part or assembly as Wavefront OBJ (+MTL).
    /// </summary>
    [ComVisible(true)]
    [Guid("6C1E3F2A-8B4D-4E7A-9F21-3D5C7A9B0E14")]
    [ProgId("SwObjExporter.Addin")]
    public class SwAddin : ISwAddin
    {
        private const int CmdGroupId = 7301;
        private const int CmdExportId = 0;

        private ISldWorks _swApp;
        private CommandManager _cmdMgr;
        private int _cookie;

        // ---------------------------------------------------------------
        // ISwAddin
        // ---------------------------------------------------------------
        public bool ConnectToSW(object ThisSW, int Cookie)
        {
            _swApp = (ISldWorks)ThisSW;
            _cookie = Cookie;

            _swApp.SetAddinCallbackInfo2(0, this, _cookie);
            _cmdMgr = _swApp.GetCommandManager(_cookie);
            CreateCommands();
            return true;
        }

        public bool DisconnectFromSW()
        {
            try
            {
                if (_cmdMgr != null)
                {
                    _cmdMgr.RemoveCommandGroup(CmdGroupId);
                    Marshal.ReleaseComObject(_cmdMgr);
                }
            }
            catch { /* ignore errors on shutdown */ }

            _cmdMgr = null;
            if (_swApp != null) Marshal.ReleaseComObject(_swApp);
            _swApp = null;

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return true;
        }

        private void CreateCommands()
        {
            int errors = 0;
            CommandGroup grp = _cmdMgr.CreateCommandGroup2(
                CmdGroupId, L.MenuGroup, L.MenuTooltip, L.MenuHint,
                -1, true, ref errors);

            grp.AddCommandItem2(
                L.MenuItem, -1, L.MenuHint, L.MenuTooltip, -1,
                "ExportObj", "ExportObjEnable",
                CmdExportId, (int)swCommandItemType_e.swMenuItem);

            grp.HasToolbar = false;
            grp.HasMenu = true;
            grp.Activate();
        }

        // ---------------------------------------------------------------
        // Command callbacks (called by name from SOLIDWORKS, must be public)
        // ---------------------------------------------------------------
        public int ExportObjEnable()
        {
            if (_swApp == null) return 0;
            var doc = _swApp.ActiveDoc as ModelDoc2;
            if (doc == null) return 0;
            int t = doc.GetType();
            return (t == (int)swDocumentTypes_e.swDocPART || t == (int)swDocumentTypes_e.swDocASSEMBLY) ? 1 : 0;
        }

        public void ExportObj()
        {
            var doc = _swApp.ActiveDoc as ModelDoc2;
            if (doc == null)
            {
                Msg(L.NoDoc, swMessageBoxIcon_e.swMbWarning);
                return;
            }

            int type = doc.GetType();
            if (type != (int)swDocumentTypes_e.swDocPART && type != (int)swDocumentTypes_e.swDocASSEMBLY)
            {
                Msg(L.WrongDocType, swMessageBoxIcon_e.swMbWarning);
                return;
            }

            IWin32Window owner = GetOwner();

            ExportOptions opts;
            using (var form = new OptionsForm())
            {
                if (form.ShowDialog(owner) != DialogResult.OK) return;
                opts = form.Options;
            }

            string baseName = Path.GetFileNameWithoutExtension(doc.GetPathName());
            if (string.IsNullOrEmpty(baseName))
                baseName = Path.GetFileNameWithoutExtension(doc.GetTitle() ?? "model");

            string initialDir = Path.GetDirectoryName(doc.GetPathName());

            string target;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = L.SaveDialogTitle;
                sfd.Filter = "Wavefront OBJ (*.obj)|*.obj";
                sfd.DefaultExt = "obj";
                sfd.AddExtension = true;
                sfd.OverwritePrompt = true;
                sfd.FileName = baseName + ".obj";
                if (!string.IsNullOrEmpty(initialDir) && Directory.Exists(initialDir))
                    sfd.InitialDirectory = initialDir;

                if (sfd.ShowDialog(owner) != DialogResult.OK) return;
                target = sfd.FileName;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                var exporter = new ObjExporter();
                ExportResult r = exporter.Export(doc, target, opts);
                Cursor.Current = Cursors.Default;

                string msg = L.Summary(target, r.Objects, r.Vertices, r.Triangles, r.Materials);

                if (r.Warnings.Count > 0)
                    msg += "\n\n" + L.Warnings + "\n- " + string.Join("\n- ", r.Warnings);

                Msg(msg, r.Triangles > 0 ? swMessageBoxIcon_e.swMbInformation : swMessageBoxIcon_e.swMbWarning);
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                Msg(L.ExportFailed + "\n" + ex.Message, swMessageBoxIcon_e.swMbStop);
            }
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------
        private void Msg(string text, swMessageBoxIcon_e icon)
        {
            _swApp.SendMsgToUser2(text, (int)icon, (int)swMessageBoxBtn_e.swMbOk);
        }

        private IWin32Window GetOwner()
        {
            try
            {
                var frame = (Frame)_swApp.Frame();
                return new WindowWrapper(new IntPtr(frame.GetHWndx64()));
            }
            catch
            {
                return null;
            }
        }

        private sealed class WindowWrapper : IWin32Window
        {
            private readonly IntPtr _h;
            public WindowWrapper(IntPtr handle) { _h = handle; }
            public IntPtr Handle { get { return _h; } }
        }

        // ---------------------------------------------------------------
        // COM registration (called by RegAsm /codebase)
        // ---------------------------------------------------------------
        [ComRegisterFunction]
        public static void RegisterFunction(Type t)
        {
            string guid = "{" + t.GUID.ToString() + "}";

            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\SolidWorks\Addins\" + guid))
            {
                key.SetValue(null, 1); // 1 = load at SOLIDWORKS startup
                key.SetValue("Description", L.AddinDescription);
                key.SetValue("Title", L.AddinTitle);
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\SolidWorks\AddInsStartup\" + guid))
            {
                key.SetValue(null, 1);
            }
        }

        [ComUnregisterFunction]
        public static void UnregisterFunction(Type t)
        {
            string guid = "{" + t.GUID.ToString() + "}";
            try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\SolidWorks\Addins\" + guid, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\SolidWorks\AddInsStartup\" + guid, false); } catch { }
        }
    }
}
