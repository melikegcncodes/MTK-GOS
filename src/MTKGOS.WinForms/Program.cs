namespace MTKGOS.WinForms
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            // MTKGOS.Application katman adıyla karışmaması için WinForms sınıfı açık yazılır.
            System.Windows.Forms.Application.Run(new Accounts.LoginApplicationContext());
        }
    }
}
