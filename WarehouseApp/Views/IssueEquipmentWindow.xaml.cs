using System.Windows;
using WarehouseApp.ViewModels;

namespace WarehouseApp.Views
{
    public partial class IssueEquipmentWindow : Window
    {
        public IssueEquipmentWindow()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is IssueEquipmentViewModel vm)
            {
                vm.SaveAction = () =>
                {
                    DialogResult = true;
                    Close();
                };
                vm.CancelAction = () =>
                {
                    DialogResult = false;
                    Close();
                };
            }
        }
    }
}