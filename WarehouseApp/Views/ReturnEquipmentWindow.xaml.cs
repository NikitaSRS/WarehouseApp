using System.Windows;
using WarehouseApp.ViewModels;

namespace WarehouseApp.Views
{
    public partial class ReturnEquipmentWindow : Window
    {
        public ReturnEquipmentWindow()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is ReturnEquipmentViewModel vm)
            {
                vm.SaveAction = () => { DialogResult = true; Close(); };
                vm.CancelAction = () => { DialogResult = false; Close(); };
            }
        }
    }
}