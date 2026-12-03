using System;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;

namespace WarehouseApp.ViewModels
{
    public class EquipmentEditorViewModel : ViewModelBase
    {
        public Equipment Equipment { get; }

        public string[] Statuses { get; } = { "На складе", "В ремонте", "Списан", "Заказано" };
        public string[] Categories { get; } = { "Ноутбук", "Монитор", "Принтер", "Системный блок", "Мышь", "Клавиатура", "Мышь", "Комплектующие", "Гарнитура", "Электричество", "Другое" };

        // Обёртка статуса
        public string Status
        {
            get => Equipment.Status;
            set
            {
                if (Equipment.Status == value) return;
                Equipment.Status = value;
                OnPropertyChanged();
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public Action? SaveAction { get; set; }
        public Action? CancelAction { get; set; }

        public EquipmentEditorViewModel(Equipment equipment)
        {
            Equipment = equipment;
            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => CancelAction?.Invoke());
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(Equipment.Name))
            {
                MessageBox.Show("Укажите наименование.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (Equipment.Quantity <= 0)
            {
                MessageBox.Show("Количество должно быть больше 0.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveAction?.Invoke();
        }
    }
}