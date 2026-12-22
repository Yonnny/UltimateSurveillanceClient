using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ApiInterface;

namespace UltimateSurveillanceClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // חומרי לימוד:
        // https://docs.google.com/document/d/1_RHVPilPpuEVX1dQtfMvDBN09RmgxZxgAZ62X05SS-o/edit?tab=t.0
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new LogInPage());
        }

        public void NavigateTo(Page page)
        {
            MainFrame.Navigate(page);
        }
    }
}