using System;
using System.Threading;
using System.Windows.Forms;
using TranslatorApp.UI;

namespace TranslatorApp
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Yakalanmamış bir hata olursa uygulama kapanmasın; kullanıcıya anlaşılır mesaj gösterilsin.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += BeklenmeyenHata;

            Application.Run(new MainForm());
        }

        private static void BeklenmeyenHata(object sender, ThreadExceptionEventArgs e)
        {
            MessageBox.Show("Beklenmeyen bir hata oluştu, ancak uygulama çalışmaya devam ediyor.\n\n" +
                            e.Exception.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
