using System.Globalization;
using System.IO;
using System.Media;
using System.Windows;
using Microsoft.Win32;

namespace SolarOfThings.ResearchExporter;

public partial class MainWindow : Window
{
    private R2Settings _saved;
    public MainWindow()
    {
        InitializeComponent();
        _saved=R2Settings.Load(R2Settings.LocalRoot,out var failed);
        DatabasePathTextBox.Text=string.IsNullOrWhiteSpace(_saved.DatabasePath)?DetectDatabasePath()??"":_saved.DatabasePath;
        OutputFolderTextBox.Text=string.IsNullOrWhiteSpace(_saved.OutputFolder)?
            Path.GetDirectoryName(DatabasePathTextBox.Text)??Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory):_saved.OutputFolder;
        if(string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))OutputFolderTextBox.Text=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        WeatherCheck.IsChecked=_saved.IncludeWeather;
        if(_saved.Site is SiteLocation site)
        {
            LatitudeBox.Text=R2Csv.F(site.Latitude);LongitudeBox.Text=R2Csv.F(site.Longitude);
            TiltBox.Text=R2Csv.F(site.TiltDegrees);AzimuthBox.Text=R2Csv.F(site.AzimuthNorthClockwiseDegrees);
            ContextBox.Text=site.PanelContext;
        }
        if(failed)StatusText.Text="No se pudo leer la configuración anterior; revisa las ubicaciones.";
    }
    private void BrowseDatabase_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title="Seleccionar energy.db",Filter="SQLite energy.db|energy.db|SQLite (*.db)|*.db|Todos los archivos|*.*",CheckFileExists=true};
        if(File.Exists(DatabasePathTextBox.Text))dialog.FileName=DatabasePathTextBox.Text;
        if(dialog.ShowDialog(this)==true)
        {
            DatabasePathTextBox.Text=dialog.FileName;
            if(string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))OutputFolderTextBox.Text=Path.GetDirectoryName(dialog.FileName)??"";
        }
    }
    private void BrowseOutput_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Seleccionar carpeta de salida",Multiselect=false};
        if(Directory.Exists(OutputFolderTextBox.Text))dialog.InitialDirectory=OutputFolderTextBox.Text;
        if(dialog.ShowDialog(this)==true)OutputFolderTextBox.Text=dialog.FolderName;
    }
    private static double? Optional(string text,string field)=>
        string.IsNullOrWhiteSpace(text)?null:R2Settings.ParseNumber(text,field);
    private async void Generate_Click(object sender,RoutedEventArgs e)
    {
        R2Settings options;
        string? saveWarning=null;
        try
        {
            var database=DatabasePathTextBox.Text.Trim();var output=OutputFolderTextBox.Text.Trim();
            if(!File.Exists(database))throw new ArgumentException("No se encontró la base de datos indicada.");
            if(string.IsNullOrWhiteSpace(output))throw new ArgumentException("Selecciona una carpeta de salida.");
            var include=WeatherCheck.IsChecked==true;var site=_saved.Site;
            if(include)
            {
                site=new SiteLocation(R2Settings.ParseNumber(LatitudeBox.Text,"latitud"),
                    R2Settings.ParseNumber(LongitudeBox.Text,"longitud"),Optional(TiltBox.Text,"inclinación"),
                    Optional(AzimuthBox.Text,"azimut"),ContextBox.Text.Trim());
                site.Validate();
            }
            options=new R2Settings(Path.GetFullPath(database),Path.GetFullPath(output),include,site);
            Directory.CreateDirectory(options.OutputFolder);
            try{options.Save(R2Settings.LocalRoot);_saved=options;}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {saveWarning="No se pudieron guardar las preferencias locales; la exportación continuará.";}
        }
        catch(Exception ex)
        {
            MessageBox.Show(this,ex.Message,"Research Exporter R2",MessageBoxButton.OK,MessageBoxImage.Warning);return;
        }
        InputPanel.IsEnabled=false;GenerateButton.IsEnabled=false;
        ProgressLabel.Visibility=Visibility.Visible;ProgressBar.Visibility=Visibility.Visible;ProgressBar.Value=0;
        StatusText.Text=saveWarning??"";
        var total=options.IncludeWeather?5:4;
        var progress=new Progress<ExportProgress>(p=>
        {
            ProgressBar.Value=p.Percent;
            ProgressLabel.Text=$"Paso {p.Step}/{total} · {p.Message}";
        });
        try
        {
            var result=await Task.Run(()=>R2PackageExporter.ExportAsync(options,progress));
            ProgressBar.Value=100;
            ProgressLabel.Text=$"Paso {total}/{total} · Paquete generado";
            var message=result.WeatherStatus switch
            {
                "COMPLETE"=>"Meteorología completa según variables y horas solicitadas.",
                "PARTIAL"=>"Meteorología PARCIAL. Revisa weather_sources.json y quality_control.json; el ZIP conserva datos energéticos.",
                "UNAVAILABLE"=>"Meteorología NO DISPONIBLE. Revisa conexión/cobertura y vuelve a intentar; el ZIP conserva datos energéticos.",
                _=>"Paquete clásico R1; meteorología no solicitada."
            };
            StatusText.Text=message+Environment.NewLine+"Archivo: "+result.ZipPath+
                (saveWarning is null?"":Environment.NewLine+saveWarning);
            SystemSounds.Asterisk.Play();
        }
        catch(Exception ex)
        {
            ProgressLabel.Text="Exportación fallida";StatusText.Text=ex.Message;
            MessageBox.Show(this,ex.Message,"Research Exporter R2",MessageBoxButton.OK,MessageBoxImage.Error);
        }
        finally{InputPanel.IsEnabled=true;GenerateButton.IsEnabled=true;}
    }
    private static string? DetectDatabasePath()
    {
        var candidates=new[]{
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"SolarEnergyMonitor","Data","energy.db"),
            Path.Combine(AppContext.BaseDirectory,"Data","energy.db"),
            Path.Combine(AppContext.BaseDirectory,"energy.db")
        };
        return candidates.FirstOrDefault(File.Exists);
    }
}
