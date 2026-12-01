using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;

namespace WarehouseApp.ViewModels
{
    public class EquipmentEditorViewModel : ViewModelBase
    {
        public Equipment Equipment { get; }

        public string[] Statuses { get; } = { "На складе", "Выдан", "В ремонте", "Списан" };
        public string[] Categories { get; } = { "Ноутбук", "Монитор", "Принтер", "Системный блок", "Периферия", "Другое" };

        // Обёртка статуса — чтобы UI узнавал об изменении
        public string Status
        {
            get => Equipment.Status;
            set
            {
                if (Equipment.Status == value) return;
                Equipment.Status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsIssued));

                if (IsIssued)
                {
                    if (Equipment.IssuedDate == null)
                    {
                        Equipment.IssuedDate = DateTime.Today;
                        OnPropertyChanged(nameof(IssuedDate));
                    }
                }
                else
                {
                    Equipment.IssuedTo = string.Empty;
                    Equipment.IssuedDate = null;
                    OnPropertyChanged(nameof(IssuedTo));
                    OnPropertyChanged(nameof(IssuedDate));
                }
            }
        }

        public string IssuedTo
        {
            get => Equipment.IssuedTo;
            set { Equipment.IssuedTo = value; OnPropertyChanged(); }
        }

        // Обёртка для DatePicker, чтобы UI видел изменения при очистке
        public DateTime? IssuedDate
        {
            get => Equipment.IssuedDate;
            set
            {
                Equipment.IssuedDate = value;
                OnPropertyChanged();
            }
        }

        // Видимость поля «Кому выдан»
        public bool IsIssued => Equipment.Status == "Выдан";

        public Action? SaveAction { get; set; }    // закрыть с DialogResult = true
        public Action? CancelAction { get; set; }  // закрыть с DialogResult = false

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public EquipmentEditorViewModel(Equipment equipment)
        {
            Equipment = equipment;
            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => CancelAction?.Invoke());
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(Equipment.Name)) { /* ... */ return; }
            if (Equipment.Quantity <= 0) { /* ... */ return; }
            if (IsIssued && string.IsNullOrWhiteSpace(Equipment.IssuedTo))
            {
                MessageBox.Show("Укажите, кому выдан предмет.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SaveAction?.Invoke();
        }
    }
}