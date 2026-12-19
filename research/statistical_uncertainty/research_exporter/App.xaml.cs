using System.IO;
using System.Windows;

namespace SolarOfThings.ResearchExporter;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args.Length==2&&e.Args[0]=="--self-test")
        {
            try
            {
                Task.Run(()=>R2SelfTest.RunAsync(Path.GetFullPath(e.Args[1]))).GetAwaiter().GetResult();
                Shutdown(0);
            }
            catch{Shutdown(1);}
            return;
        }
        new MainWindow().Show();
    }
}
