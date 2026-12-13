using System.Diagnostics;
using System.Runtime.InteropServices;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Services;

/// <summary>
/// Opens a new mail in the mail program of the user, with a file attached. Uses Simple MAPI
/// (Outlook, Thunderbird and others). Without MAPI, it opens a mailto link and shows the file in
/// the Explorer, so that the user can attach it.
/// </summary>
public static class MailService
{
    public enum Result
    {
        MailOpened,
        FallbackOpened,
        Failed,
    }

    public static Result SendWithAttachment(
        string to,
        string subject,
        string body,
        string attachment
    )
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                var code = Mapi.Send(to, subject, body, attachment);
                if (code is 0 or 1)
                {
                    // 1 = the user cancelled the mail. That is not an error.
                    return Result.MailOpened;
                }
                Log.Warn($"MAPISendMail returned {code}. Lyra uses mailto instead.");
            }
            catch (Exception ex)
                when (ex is DllNotFoundException or EntryPointNotFoundException or SEHException)
            {
                Log.Warn("Simple MAPI is not available: " + ex.Message);
            }
        }
        try
        {
            var uri =
                $"mailto:{Uri.EscapeDataString(to)}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(body)}";
            Process.Start(new ProcessStartInfo { FileName = uri, UseShellExecute = true });
            ShowInExplorer(attachment);
            return Result.FallbackOpened;
        }
        catch (Exception ex)
        {
            Log.Warn("Cannot open a mail: " + ex.Message);
            ShowInExplorer(attachment);
            return Result.Failed;
        }
    }

    public static void ShowInExplorer(string path)
    {
        try
        {
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{path}\"",
                    UseShellExecute = false,
                }
            );
        }
        catch (Exception ex)
        {
            Log.Warn("Cannot open the Explorer: " + ex.Message);
        }
    }

    private static class Mapi
    {
        private const int MapiLogonUi = 0x1;
        private const int MapiDialog = 0x8;
        private const int MapiTo = 1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MapiMessageW
        {
            public int Reserved;
            public string? Subject;
            public string? NoteText;
            public string? MessageType;
            public string? DateReceived;
            public string? ConversationId;
            public int Flags;
            public IntPtr Originator;
            public int RecipCount;
            public IntPtr Recips;
            public int FileCount;
            public IntPtr Files;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MapiRecipDescW
        {
            public int Reserved;
            public int RecipClass;
            public string? Name;
            public string? Address;
            public int EIDSize;
            public IntPtr EntryID;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MapiFileDescW
        {
            public int Reserved;
            public int Flags;
            public int Position;
            public string? PathName;
            public string? FileName;
            public IntPtr FileType;
        }

        [DllImport("MAPI32.DLL", CharSet = CharSet.Unicode, EntryPoint = "MAPISendMailW")]
        private static extern int MAPISendMailW(
            IntPtr session,
            IntPtr uiParam,
            ref MapiMessageW message,
            int flags,
            int reserved
        );

        public static int Send(string to, string subject, string body, string attachment)
        {
            var recip = new MapiRecipDescW
            {
                RecipClass = MapiTo,
                Name = to,
                Address = "SMTP:" + to,
            };
            var file = new MapiFileDescW
            {
                Position = -1,
                PathName = attachment,
                FileName = Path.GetFileName(attachment),
            };
            var recipPtr = IntPtr.Zero;
            var filePtr = IntPtr.Zero;
            try
            {
                var message = new MapiMessageW { Subject = subject, NoteText = body };
                if (to.Length > 0)
                {
                    recipPtr = Marshal.AllocHGlobal(Marshal.SizeOf<MapiRecipDescW>());
                    Marshal.StructureToPtr(recip, recipPtr, false);
                    message.RecipCount = 1;
                    message.Recips = recipPtr;
                }
                filePtr = Marshal.AllocHGlobal(Marshal.SizeOf<MapiFileDescW>());
                Marshal.StructureToPtr(file, filePtr, false);
                message.FileCount = 1;
                message.Files = filePtr;
                return MAPISendMailW(
                    IntPtr.Zero,
                    IntPtr.Zero,
                    ref message,
                    MapiLogonUi | MapiDialog,
                    0
                );
            }
            finally
            {
                if (recipPtr != IntPtr.Zero)
                {
                    Marshal.DestroyStructure<MapiRecipDescW>(recipPtr);
                    Marshal.FreeHGlobal(recipPtr);
                }
                if (filePtr != IntPtr.Zero)
                {
                    Marshal.DestroyStructure<MapiFileDescW>(filePtr);
                    Marshal.FreeHGlobal(filePtr);
                }
            }
        }
    }
}
