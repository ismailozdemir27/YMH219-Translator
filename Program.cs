using System;
using System.Windows.Forms;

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

            using var placeholderForm = new Form
            {
                Text = "YMH 219 - Çok Dilli Sözlük ve Çeviri (1. Aşama Kurulum) | İsmail Özdemir (250541109)",
                Width = 860,
                Height = 500,
                StartPosition = FormStartPosition.CenterScreen
            };

            Application.Run(placeholderForm);
        }
    }
}
