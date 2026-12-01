using System.Windows;
using WarehouseApp.ViewModels;

namespace WarehouseApp.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = new MainViewModel();
            DataContext = vm;
            vm.FocusSearchRequested += () => SearchBox.Focus();
        }
    }
}
