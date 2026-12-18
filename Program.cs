using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FarFarWestSaveTransfer
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                return RunCli(args);
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCli(string[] args)
        {
            try
            {
                if (args.Length == 1 && string.Equals(args[0], "--check-game", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine(SaveCrypto.IsGameRunning() ? "RUNNING" : "NOT_RUNNING");
                    return 0;
                }

                if (args.Length == 2 && string.Equals(args[0], "--detect", StringComparison.OrdinalIgnoreCase))
                {
                    List<DetectedAccount> found = SaveCrypto.DetectLocalSteamIds(args[1]);
                    for (int i = 0; i < found.Count; i++)
                    {
                        Console.WriteLine(found[i].ToString());
                    }
                    return 0;
                }

                if (args.Length == 4)
                {
                    TransferResult tr = SaveCrypto.TransferToFile(args[0], args[1], args[2], args[3], false, false);
                    Console.WriteLine(string.Format("OK: {0} ({1} bytes)", tr.OutputPath, tr.OutputSize));
                    return 0;
                }

                Console.Error.WriteLine("Usage:");
                Console.Error.WriteLine("  FarFarWestSaveTransfer.exe <inputSave> <sourceSteamId> <targetSteamId> <outputSave>");
                Console.Error.WriteLine("  FarFarWestSaveTransfer.exe --detect <saveGamesDir>");
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
        }
    }
}
