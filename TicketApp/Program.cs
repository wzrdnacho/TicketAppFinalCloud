using Krypton.Toolkit;
using System;
using System.Windows.Forms;
using TicketApp.Forms;

namespace TicketApp
{
    internal static class Program
    {
        static KryptonManager kryptonManager;

        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            kryptonManager = new KryptonManager
            {
                GlobalPaletteMode = PaletteMode.SparkleBlue
            };

            Application.Run(new LoginForm());
        }
    }
}