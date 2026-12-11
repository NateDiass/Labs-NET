using System;
using System.Windows.Forms;

namespace ProcessManagerApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new ProcessManagerForm());
        }
    }
}
