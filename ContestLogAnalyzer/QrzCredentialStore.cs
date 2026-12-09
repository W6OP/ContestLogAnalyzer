using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Saves the QRZ.com user name and password in Windows Credential Manager,
    /// encrypted by Windows for the signed-in Windows user. The entry shows in
    /// Control Panel > Credential Manager > Windows Credentials as
    /// "W6OP.ContestLogAnalyzer:QRZ.com", where it can also be removed.
    /// Nothing is written to the program's settings or any file.
    /// </summary>
    internal static class QrzCredentialStore
    {
        private const string Target = "W6OP.ContestLogAnalyzer:QRZ.com";

        private const int CRED_TYPE_GENERIC = 1;
        // kept for this Windows user on this computer
        private const int CRED_PERSIST_LOCAL_MACHINE = 2;
        private const int ERROR_NOT_FOUND = 1168;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct CREDENTIAL
        {
            public int Flags;
            public int Type;
            public string TargetName;
            public string Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredRead(string target, int type, int reservedFlag, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredWrite(ref CREDENTIAL credential, int flags);

        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredDelete(string target, int type, int flags);

        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr buffer);

        /// <summary>
        /// Read the saved QRZ.com user name and password.
        /// </summary>
        /// <returns>False if none are saved.</returns>
        public static bool TryRead(out string userId, out string password)
        {
            userId = null;
            password = null;

            if (!CredRead(Target, CRED_TYPE_GENERIC, 0, out IntPtr pointer))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == ERROR_NOT_FOUND)
                {
                    return false;
                }

                throw new Win32Exception(error);
            }

            try
            {
                CREDENTIAL credential = (CREDENTIAL)Marshal.PtrToStructure(pointer, typeof(CREDENTIAL));
                userId = credential.UserName;
                password = credential.CredentialBlobSize > 0
                    ? Marshal.PtrToStringUni(credential.CredentialBlob, credential.CredentialBlobSize / 2)
                    : "";
            }
            finally
            {
                CredFree(pointer);
            }

            return !string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(password);
        }

        /// <summary>
        /// Save the QRZ.com user name and password, replacing any saved before.
        /// </summary>
        public static void Save(string userId, string password)
        {
            byte[] blob = Encoding.Unicode.GetBytes(password);
            IntPtr blobPointer = Marshal.AllocHGlobal(blob.Length);

            try
            {
                Marshal.Copy(blob, 0, blobPointer, blob.Length);

                CREDENTIAL credential = new CREDENTIAL
                {
                    Type = CRED_TYPE_GENERIC,
                    TargetName = Target,
                    Comment = "QRZ.com logon for the W6OP Contest Log Analyzer",
                    CredentialBlobSize = blob.Length,
                    CredentialBlob = blobPointer,
                    Persist = CRED_PERSIST_LOCAL_MACHINE,
                    UserName = userId
                };

                if (!CredWrite(ref credential, 0))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            finally
            {
                // don't leave the password in unmanaged memory
                Marshal.Copy(new byte[blob.Length], 0, blobPointer, blob.Length);
                Marshal.FreeHGlobal(blobPointer);
                Array.Clear(blob, 0, blob.Length);
            }
        }

        /// <summary>
        /// Remove the saved QRZ.com logon, if there is one.
        /// </summary>
        public static void Delete()
        {
            if (!CredDelete(Target, CRED_TYPE_GENERIC, 0))
            {
                int error = Marshal.GetLastWin32Error();
                if (error != ERROR_NOT_FOUND)
                {
                    throw new Win32Exception(error);
                }
            }
        }
    }
}
