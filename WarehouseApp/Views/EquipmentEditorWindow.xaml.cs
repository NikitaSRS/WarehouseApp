using System.Windows;
using WarehouseApp.ViewModels;

namespace WarehouseApp.Views
{
    public partial class EquipmentEditorWindow : Window
    {
        public EquipmentEditorWindow()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is EquipmentEditorViewModel vm)
            {
                vm.SaveAction = () =>
                {
                    DialogResult = true;
                    Close();
                };
                vm.CancelAction = () =>
                {
                    DialogResult = false;   // ← ключевая строка
                    Close();
                };
            }
        }
    }
}
